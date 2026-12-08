import { RequestStatus } from '../../models/enums/request-status.enum';

/** All status values */
export const AllStatuses: RequestStatus[] = [
  RequestStatus.New,
  RequestStatus.InProgress,
  RequestStatus.Waiting,
  RequestStatus.Completed
];

/** Translation keys for status labels */
export const StatusTranslationKeys: { [key in RequestStatus]: string } = {
  [RequestStatus.New]: 'STATUS.NEW',
  [RequestStatus.InProgress]: 'STATUS.IN_PROGRESS',
  [RequestStatus.Waiting]: 'STATUS.WAITING',
  [RequestStatus.Completed]: 'STATUS.COMPLETED'
};

/** CSS classes for status badges */
export const StatusCssClasses: { [key in RequestStatus]: string } = {
  [RequestStatus.New]: 'badge-new',
  [RequestStatus.InProgress]: 'badge-inprogress',
  [RequestStatus.Waiting]: 'badge-waiting',
  [RequestStatus.Completed]: 'badge-completed'
};

/** CSS classes for status stats */
export const StatusStatClasses: { [key in RequestStatus]: string } = {
  [RequestStatus.New]: 'stat-new',
  [RequestStatus.InProgress]: 'stat-inprogress',
  [RequestStatus.Waiting]: 'stat-waiting',
  [RequestStatus.Completed]: 'stat-completed'
};
