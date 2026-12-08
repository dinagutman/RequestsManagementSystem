import { RequestStatus } from '../enums/request-status.enum';

export interface StatusHistoryEntry {
  id: number;
  requestId: number;
  previousStatus: RequestStatus;
  newStatus: RequestStatus;
  changedAt: string;
  changedBy: string;
}

export interface FilterOptions {
  organizations: string[];
  assignees: string[];
}
