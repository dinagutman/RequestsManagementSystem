import { RequestStatus } from '../enums/request-status.enum';
import { RequestPriority } from '../enums/request-priority.enum';

export interface RequestQueryParams {
  pageNumber?: number;
  pageSize?: number;
  searchTerm?: string;
  status?: RequestStatus | null;
  priority?: RequestPriority | null;
  organizationName?: string | null;
  assignedTo?: string | null;
  /** yyyy-MM-dd */
  createdFrom?: string | null;
  /** yyyy-MM-dd (inclusive) */
  createdTo?: string | null;
  sortBy?: string;
  sortDescending?: boolean;
}
