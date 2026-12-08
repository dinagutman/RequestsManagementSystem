import { Component, OnInit, signal, inject, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, switchMap, catchError, EMPTY, tap } from 'rxjs';
import { RequestService } from '../../services/request.service';
import { RequestEventsService } from '../../services/request-events.service';
import { RequestAggregation, RequestStatus, RequestPriority } from '../../models';
import {
  AllStatuses,
  AllPriorities,
  StatusTranslationKeys,
  StatusStatClasses,
  PriorityTranslationKeys,
  PriorityStatClasses
} from '../../core';
import { LoadingSpinnerComponent } from '../shared/loading-spinner/loading-spinner.component';

@Component({
  selector: 'app-aggregation-panel',
  standalone: true,
  imports: [CommonModule, TranslateModule, LoadingSpinnerComponent],
  templateUrl: './aggregation-panel.component.html',
  styleUrls: ['./aggregation-panel.component.scss']
})
export class AggregationPanelComponent implements OnInit {
  private readonly requestService = inject(RequestService);
  private readonly events = inject(RequestEventsService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);
  private readonly load$ = new Subject<{ silent: boolean }>();

  aggregation = signal<RequestAggregation | null>(null);
  isLoading = signal(true);
  error = signal<string | null>(null);

  readonly statuses = AllStatuses;
  readonly priorities = AllPriorities;

  ngOnInit(): void {
    this.load$
      .pipe(
        tap(({ silent }) => {
          // A refresh after an update keeps the old numbers on screen instead of a spinner.
          if (!silent) this.isLoading.set(true);
          this.error.set(null);
        }),
        switchMap(() => this.requestService.getAggregations().pipe(
          catchError(err => {
            this.error.set(err.message || this.translate.instant('COMMON.ERROR'));
            this.isLoading.set(false);
            return EMPTY;
          })
        )),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe(data => {
        this.aggregation.set(data);
        this.isLoading.set(false);
      });

    // The server invalidates its cache on every status change, so re-reading returns fresh numbers.
    this.events.statusChanged$
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load$.next({ silent: true }));

    this.loadAggregations();
  }

  loadAggregations(): void {
    this.load$.next({ silent: false });
  }

  getStatusTranslationKey(status: RequestStatus): string {
    return StatusTranslationKeys[status];
  }

  getStatusStatClass(status: RequestStatus): string {
    return StatusStatClasses[status];
  }

  getPriorityTranslationKey(priority: RequestPriority): string {
    return PriorityTranslationKeys[priority];
  }

  getPriorityStatClass(priority: RequestPriority): string {
    return PriorityStatClasses[priority];
  }
}
