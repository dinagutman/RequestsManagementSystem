import { RequestPriority } from '../../models/enums/request-priority.enum';

/** All priority values */
export const AllPriorities: RequestPriority[] = [
  RequestPriority.Low,
  RequestPriority.Medium,
  RequestPriority.High
];

/** Translation keys for priority labels */
export const PriorityTranslationKeys: { [key in RequestPriority]: string } = {
  [RequestPriority.Low]: 'PRIORITY.LOW',
  [RequestPriority.Medium]: 'PRIORITY.MEDIUM',
  [RequestPriority.High]: 'PRIORITY.HIGH'
};

/** CSS classes for priority badges */
export const PriorityCssClasses: { [key in RequestPriority]: string } = {
  [RequestPriority.Low]: 'badge-low',
  [RequestPriority.Medium]: 'badge-medium',
  [RequestPriority.High]: 'badge-high'
};

/** CSS classes for priority stats */
export const PriorityStatClasses: { [key in RequestPriority]: string } = {
  [RequestPriority.Low]: 'stat-low',
  [RequestPriority.Medium]: 'stat-medium',
  [RequestPriority.High]: 'stat-high'
};
