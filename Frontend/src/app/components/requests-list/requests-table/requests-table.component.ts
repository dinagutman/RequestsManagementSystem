import { Component, computed, input, output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { Request, RequestStatus, RequestPriority } from '../../../models';
import {
  StatusCssClasses,
  StatusTranslationKeys,
  PriorityCssClasses,
  PriorityTranslationKeys
} from '../../../core';
import { formatDate } from '../../../utils';
import { SortableHeaderComponent } from '../../shared/sortable-header/sortable-header.component';

// Icon mappings for status
const StatusIcons: Record<RequestStatus, string> = {
  [RequestStatus.New]: 'fiber_new',
  [RequestStatus.InProgress]: 'autorenew',
  [RequestStatus.Waiting]: 'hourglass_top',
  [RequestStatus.Completed]: 'check_circle'
};

// Icon mappings for priority
const PriorityIcons: Record<RequestPriority, string> = {
  [RequestPriority.Low]: 'keyboard_arrow_down',
  [RequestPriority.Medium]: 'remove',
  [RequestPriority.High]: 'keyboard_double_arrow_up'
};

@Component({
  selector: 'app-requests-table',
  standalone: true,
  imports: [CommonModule, TranslateModule, SortableHeaderComponent],
  templateUrl: './requests-table.component.html',
  styleUrls: ['./requests-table.component.scss']
})
export class RequestsTableComponent {
  requests = input.required<Request[]>();
  sortBy = input<string>('createdAt');
  sortDescending = input<boolean>(true);
  updatingRequestIds = input<ReadonlySet<number>>(new Set());
  selectedIds = input<ReadonlySet<number>>(new Set());

  sortChange = output<string>();
  statusUpdate = output<{ request: Request; newStatus: RequestStatus }>();
  selectionToggle = output<Request>();
  selectAllToggle = output<boolean>();
  historyOpen = output<Request>();

  allSelected = computed(() =>
    this.requests().length > 0 && this.requests().every(r => this.selectedIds().has(r.id)));

  readonly StatusCssClasses = StatusCssClasses;
  readonly StatusTranslationKeys = StatusTranslationKeys;
  readonly StatusIcons = StatusIcons;
  readonly PriorityCssClasses = PriorityCssClasses;
  readonly PriorityTranslationKeys = PriorityTranslationKeys;
  readonly PriorityIcons = PriorityIcons;
  readonly formatDate = formatDate;

  onSortChange(field: string): void {
    this.sortChange.emit(field);
  }

  /**
   * The select always shows the current status: after emitting, the DOM is reset to the
   * current value. It changes only when the server confirms the update (new request object),
   * so a failed update never leaves a wrong value on screen.
   */
  onStatusSelect(request: Request, select: HTMLSelectElement): void {
    const newStatus = Number(select.value) as RequestStatus;
    select.value = String(request.status);
    if (newStatus !== request.status) {
      this.statusUpdate.emit({ request, newStatus });
    }
  }
}
