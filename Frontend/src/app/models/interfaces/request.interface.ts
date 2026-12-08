import { RequestStatus } from '../enums/request-status.enum';
import { RequestPriority } from '../enums/request-priority.enum';

export interface Request {
  id: number;
  title: string;
  organizationName: string;
  status: RequestStatus;
  priority: RequestPriority;
  assignedTo: string | null;
  createdAt: Date;
  updatedAt: Date;
  rowVersion: string;
  /** Statuses this request may move to - the workflow rules come from the server. */
  allowedNextStatuses: RequestStatus[];
}
