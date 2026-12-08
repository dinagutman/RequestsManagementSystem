import { Component, DestroyRef, OnInit, inject, model, signal, computed } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { RequestStatus, RequestPriority, FilterOptions } from '../../../models';
import { StatusFilterOptions, PriorityFilterOptions, SortOptions } from '../../../core';
import { RequestService } from '../../../services/request.service';
import { CustomSelectComponent, SelectOption } from '../../shared/custom-select/custom-select.component';

@Component({
  selector: 'app-filters',
  standalone: true,
  imports: [TranslateModule, CustomSelectComponent],
  templateUrl: './filters.component.html',
  styleUrls: ['./filters.component.scss']
})
export class FiltersComponent implements OnInit {
  private readonly requestService = inject(RequestService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly translate = inject(TranslateService);

  selectedStatus = model<RequestStatus | null>(null);
  selectedPriority = model<RequestPriority | null>(null);
  organizationName = model<string | null>(null);
  assignedTo = model<string | null>(null);
  createdFrom = model<string | null>(null);
  createdTo = model<string | null>(null);
  sortBy = model<string>('createdAt');
  sortDescending = model<boolean>(true);

  /** Values for the organization / handler drop-downs (from the server, cached there). */
  options = signal<FilterOptions>({ organizations: [], assignees: [] });

  /** Signal to track when translations are ready */
  private translationsReady = signal(false);

  readonly statusOptions = StatusFilterOptions;
  readonly priorityOptions = PriorityFilterOptions;
  readonly sortOptions = SortOptions;

  // Computed options for custom select
  statusSelectOptions = computed<SelectOption[]>(() => {
    // Trigger recompute when translations change
    this.translationsReady();
    const all = this.translate.instant('COMMON.ALL');
    return [
      { value: '', label: all },
      ...this.statusOptions.map(opt => ({ value: opt.value.toString(), label: this.translate.instant(opt.labelKey) }))
    ];
  });

  prioritySelectOptions = computed<SelectOption[]>(() => {
    this.translationsReady();
    const all = this.translate.instant('COMMON.ALL');
    return [
      { value: '', label: all },
      ...this.priorityOptions.map(opt => ({ value: opt.value.toString(), label: this.translate.instant(opt.labelKey) }))
    ];
  });

  organizationSelectOptions = computed<SelectOption[]>(() => {
    this.translationsReady();
    const all = this.translate.instant('COMMON.ALL');
    return [
      { value: '', label: all },
      ...this.options().organizations.map(org => ({ value: org, label: org }))
    ];
  });

  assigneeSelectOptions = computed<SelectOption[]>(() => {
    this.translationsReady();
    const all = this.translate.instant('COMMON.ALL');
    return [
      { value: '', label: all },
      ...this.options().assignees.map(name => ({ value: name, label: name }))
    ];
  });

  sortSelectOptions = computed<SelectOption[]>(() => {
    this.translationsReady();
    return this.sortOptions.map(opt => ({ value: opt.value, label: this.translate.instant(opt.labelKey) }));
  });

  // Current values as strings for custom select
  statusValue = computed(() => this.selectedStatus()?.toString() ?? '');
  priorityValue = computed(() => this.selectedPriority()?.toString() ?? '');
  organizationValue = computed(() => this.organizationName() ?? '');
  assigneeValue = computed(() => this.assignedTo() ?? '');
  sortValue = computed(() => this.sortBy());

  ngOnInit(): void {
    // Wait for translations to be ready
    this.translate.onLangChange.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.translationsReady.set(!this.translationsReady()));
    
    // Initial trigger after translations load
    this.translate.get('COMMON.ALL').pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.translationsReady.set(true));

    this.requestService.getFilterOptions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: options => this.options.set(options), error: () => undefined });
  }

  onStatusChange(value: string): void {
    this.selectedStatus.set(value === '' ? null : parseInt(value, 10) as RequestStatus);
  }

  onPriorityChange(value: string): void {
    this.selectedPriority.set(value === '' ? null : parseInt(value, 10) as RequestPriority);
  }

  onOrganizationChange(value: string): void {
    this.organizationName.set(value || null);
  }

  onAssignedToChange(value: string): void {
    this.assignedTo.set(value || null);
  }

  onCreatedFromChange(value: string): void {
    this.createdFrom.set(value || null);
  }

  onCreatedToChange(value: string): void {
    this.createdTo.set(value || null);
  }

  onSortChange(value: string): void {
    this.sortBy.set(value);
  }

  onToggleSortDirection(): void {
    this.sortDescending.update(v => !v);
  }

  onClearFilters(): void {
    this.selectedStatus.set(null);
    this.selectedPriority.set(null);
    this.organizationName.set(null);
    this.assignedTo.set(null);
    this.createdFrom.set(null);
    this.createdTo.set(null);
    this.sortBy.set('createdAt');
    this.sortDescending.set(true);
  }
}
