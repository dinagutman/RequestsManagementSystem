import { Component, signal, computed, inject, DestroyRef, linkedSignal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { EMPTY, Subject, combineLatest, debounceTime, startWith, switchMap, catchError, tap } from 'rxjs';
import { RequestService } from '../../services/request.service';
import { RequestEventsService } from '../../services/request-events.service';
import {
  Request,
  RequestStatus,
  RequestPriority,
  RequestQueryParams,
  PaginatedResponse,
  ApiErrorCode,
  BulkUpdateStatusResponse
} from '../../models';
import { AppError, StatusFilterOptions } from '../../core';
import { SearchBarComponent } from './search-bar/search-bar.component';
import { FiltersComponent } from './filters/filters.component';
import { RequestsTableComponent } from './requests-table/requests-table.component';
import { PaginationComponent } from './pagination/pagination.component';
import { LoadingSpinnerComponent } from '../shared/loading-spinner/loading-spinner.component';
import { RequestHistoryComponent } from '../request-history/request-history.component';

type NoticeType = 'success' | 'warning' | 'error';
interface Notice { type: NoticeType; key: string; params?: Record<string, unknown>; text?: string; }

const MAX_BULK = 100;

@Component({
  selector: 'app-requests-list',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    SearchBarComponent,
    FiltersComponent,
    RequestsTableComponent,
    PaginationComponent,
    LoadingSpinnerComponent,
    RequestHistoryComponent
  ],
  templateUrl: './requests-list.component.html',
  styleUrls: ['./requests-list.component.scss']
})
export class RequestsListComponent {
  private readonly requestService = inject(RequestService);
  private readonly events = inject(RequestEventsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);

  // ---- data / UI state
  requests = signal<Request[]>([]);
  totalCount = signal(0);
  totalPages = signal(0);
  isLoading = signal(true);
  error = signal<string | null>(null);
  notice = signal<Notice | null>(null);
  updatingRequestIds = signal<ReadonlySet<number>>(new Set());
  selectedIds = signal<ReadonlySet<number>>(new Set());
  bulkStatus = signal<RequestStatus | null>(null);
  historyRequest = signal<Request | null>(null);

  // ---- query state (bound two-way to the search bar / filters)
  searchTerm = signal('');
  selectedStatus = signal<RequestStatus | null>(null);
  selectedPriority = signal<RequestPriority | null>(null);
  organizationName = signal<string | null>(null);
  assignedTo = signal<string | null>(null);
  createdFrom = signal<string | null>(null);
  createdTo = signal<string | null>(null);
  sortBy = signal('createdAt');
  sortDescending = signal(true);
  pageSize = signal(20);

  private readonly filters = computed(() => ({
    searchTerm: this.searchTerm() || undefined,
    status: this.selectedStatus(),
    priority: this.selectedPriority(),
    organizationName: this.organizationName(),
    assignedTo: this.assignedTo(),
    createdFrom: this.createdFrom(),
    createdTo: this.createdTo(),
    sortBy: this.sortBy(),
    sortDescending: this.sortDescending()
  }));

  /** Any filter / sort change resets paging to page 1. */
  pageNumber = linkedSignal({ source: this.filters, computation: () => 1 });

  private readonly query = computed<RequestQueryParams>(() => ({
    ...this.filters(),
    pageNumber: this.pageNumber(),
    pageSize: this.pageSize()
  }));

  /** Manual reload (retry button, after a conflict, after bulk update). */
  private readonly reload$ = new Subject<void>();

  hasActiveFilters = computed(() =>
    this.searchTerm() !== '' ||
    this.selectedStatus() !== null ||
    this.selectedPriority() !== null ||
    this.organizationName() !== null ||
    this.assignedTo() !== null ||
    this.createdFrom() !== null ||
    this.createdTo() !== null
  );

  selectedRequests = computed(() => this.requests().filter(r => this.selectedIds().has(r.id)));

  readonly statusOptions = StatusFilterOptions;
  readonly maxBulk = MAX_BULK;

  constructor() {
    // One pipeline for all loads. switchMap cancels the in-flight HTTP request when the query
    // changes again (fast typing, quick filter clicks), so an old response can never overwrite a newer one.
    // The search text itself is debounced in SearchBarComponent.
    combineLatest([toObservable(this.query), this.reload$.pipe(startWith(undefined))])
      .pipe(
        debounceTime(0), // several signals changed in the same tick -> one request
        tap(() => {
          this.isLoading.set(true);
          this.error.set(null);
        }),
        switchMap(([query]) => this.requestService.getRequests(query).pipe(
          catchError((err: AppError) => {
            this.error.set(err.message || this.translate.instant('COMMON.ERROR'));
            this.isLoading.set(false);
            return EMPTY;
          })
        )),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((response: PaginatedResponse<Request>) => {
        this.requests.set(response.items);
        this.totalCount.set(response.totalCount);
        this.totalPages.set(response.totalPages);
        this.isLoading.set(false);
        // Selection is per page - ids that are no longer shown are dropped.
        const visible = new Set(response.items.map(r => r.id));
        this.selectedIds.update(ids => new Set([...ids].filter(id => visible.has(id))));
      });
  }

  loadRequests(): void {
    this.reload$.next();
  }

  onSortChange(newSortBy: string): void {
    if (this.sortBy() === newSortBy) {
      this.sortDescending.update(v => !v);
    } else {
      this.sortBy.set(newSortBy);
      this.sortDescending.set(true);
    }
  }

  onPageChange(page: number): void {
    this.pageNumber.set(page);
  }

  // ---- single status update

  onStatusUpdate(event: { request: Request; newStatus: RequestStatus }): void {
    const { request, newStatus } = event;
    if (this.updatingRequestIds().has(request.id)) return;

    this.setUpdating(request.id, true);
    this.notice.set(null);

    this.requestService.updateStatus(request.id, newStatus, request.rowVersion)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: updated => {
          this.setUpdating(request.id, false);
          this.replaceRequest(updated);
          this.notice.set({ type: 'success', key: 'REQUESTS.UPDATED', params: { id: request.id } });
          this.events.notifyStatusChanged();
        },
        error: (err: AppError) => {
          this.setUpdating(request.id, false);
          if (err.status === 409) {
            this.notice.set({ type: 'warning', key: 'REQUESTS.UPDATED_BY_OTHER', params: { id: request.id } });
            this.loadRequests();
          } else {
            this.notice.set({ type: 'error', key: 'REQUESTS.UPDATE_ERROR', text: err.message });
          }
        }
      });
  }

  // ---- selection + bulk update

  onSelectionToggle(request: Request): void {
    this.selectedIds.update(ids => {
      const next = new Set(ids);
      if (next.has(request.id)) {
        next.delete(request.id);
      } else if (next.size < MAX_BULK) {
        next.add(request.id);
      }
      return next;
    });
  }

  onSelectAllToggle(select: boolean): void {
    this.selectedIds.set(select ? new Set(this.requests().slice(0, MAX_BULK).map(r => r.id)) : new Set());
  }

  onBulkStatusChange(value: string): void {
    this.bulkStatus.set(value === '' ? null : Number(value) as RequestStatus);
  }

  onBulkUpdate(): void {
    const status = this.bulkStatus();
    const selected = this.selectedRequests();
    if (status === null || selected.length === 0) return;

    const ids = selected.map(r => r.id);
    ids.forEach(id => this.setUpdating(id, true));
    this.notice.set(null);

    this.requestService.bulkUpdateStatus(status, selected)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: result => {
          ids.forEach(id => this.setUpdating(id, false));
          this.notice.set(this.bulkNotice(result));
          this.selectedIds.set(new Set());
          if (result.succeeded > 0) this.events.notifyStatusChanged();
          // Reload: updated rows get their new RowVersion, conflicting rows show the current data.
          this.loadRequests();
        },
        error: (err: AppError) => {
          ids.forEach(id => this.setUpdating(id, false));
          this.notice.set({ type: 'error', key: 'REQUESTS.UPDATE_ERROR', text: err.message });
        }
      });
  }

  private bulkNotice(result: BulkUpdateStatusResponse): Notice {
    const count = (code: ApiErrorCode) => result.results.filter(r => r.errorCode === code).length;
    return {
      type: result.failed === 0 ? 'success' : result.succeeded === 0 ? 'error' : 'warning',
      key: 'BULK.RESULT',
      params: {
        succeeded: result.succeeded,
        total: result.total,
        conflicts: count(ApiErrorCode.ConcurrencyConflict),
        invalid: count(ApiErrorCode.InvalidTransition) + count(ApiErrorCode.ValidationError),
        notFound: count(ApiErrorCode.NotFound)
      }
    };
  }

  // ---- history

  onHistoryOpen(request: Request): void {
    this.historyRequest.set(request);
  }

  onHistoryClose(): void {
    this.historyRequest.set(null);
  }

  onClearFilters(): void {
    this.searchTerm.set('');
    this.selectedStatus.set(null);
    this.selectedPriority.set(null);
    this.organizationName.set(null);
    this.assignedTo.set(null);
    this.createdFrom.set(null);
    this.createdTo.set(null);
    this.sortBy.set('createdAt');
    this.sortDescending.set(true);
  }

  private replaceRequest(updated: Request): void {
    this.requests.update(items => items.map(r => r.id === updated.id ? updated : r));
  }

  private setUpdating(id: number, updating: boolean): void {
    this.updatingRequestIds.update(ids => {
      const next = new Set(ids);
      if (updating) next.add(id); else next.delete(id);
      return next;
    });
  }
}
