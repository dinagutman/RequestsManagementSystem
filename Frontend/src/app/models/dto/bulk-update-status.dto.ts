import { Request } from '../interfaces/request.interface';

/** Matches the server ErrorCode enum. */
export enum ApiErrorCode {
  None = 0,
  NotFound = 1,
  ValidationError = 2,
  ConcurrencyConflict = 3,
  InvalidTransition = 4
}

export interface BulkUpdateStatusRequest {
  status: number;
  items: { id: number; rowVersion: string }[];
}

export interface BulkUpdateItemResult {
  id: number;
  success: boolean;
  errorCode: ApiErrorCode;
  message?: string;
  data?: Request;
}

export interface BulkUpdateStatusResponse {
  total: number;
  succeeded: number;
  failed: number;
  results: BulkUpdateItemResult[];
}

export interface GetStatusHistoryResponse {
  success: boolean;
  message?: string;
  data: import('../interfaces/status-history.interface').StatusHistoryEntry[];
}
