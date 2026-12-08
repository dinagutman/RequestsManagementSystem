import { RequestStatus, RequestPriority } from '../../models';
import { StatusTranslationKeys } from './status.const';
import { PriorityTranslationKeys } from './priority.const';

export interface FilterOption<T> {
  value: T;
  labelKey: string;
}

export const StatusFilterOptions: FilterOption<RequestStatus>[] = [
  { value: RequestStatus.New, labelKey: StatusTranslationKeys[RequestStatus.New] },
  { value: RequestStatus.InProgress, labelKey: StatusTranslationKeys[RequestStatus.InProgress] },
  { value: RequestStatus.Waiting, labelKey: StatusTranslationKeys[RequestStatus.Waiting] },
  { value: RequestStatus.Completed, labelKey: StatusTranslationKeys[RequestStatus.Completed] }
];

export const PriorityFilterOptions: FilterOption<RequestPriority>[] = [
  { value: RequestPriority.Low, labelKey: PriorityTranslationKeys[RequestPriority.Low] },
  { value: RequestPriority.Medium, labelKey: PriorityTranslationKeys[RequestPriority.Medium] },
  { value: RequestPriority.High, labelKey: PriorityTranslationKeys[RequestPriority.High] }
];

export const SortOptions: FilterOption<string>[] = [
  { value: 'createdAt', labelKey: 'SORT.CREATED_AT' },
  { value: 'updatedAt', labelKey: 'SORT.UPDATED_AT' },
  { value: 'title', labelKey: 'SORT.TITLE' },
  { value: 'organizationName', labelKey: 'SORT.ORGANIZATION' },
  { value: 'assignedTo', labelKey: 'SORT.ASSIGNED_TO' },
  { value: 'status', labelKey: 'SORT.STATUS' },
  { value: 'priority', labelKey: 'SORT.PRIORITY' }
];
