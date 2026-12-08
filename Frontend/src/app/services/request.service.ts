import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import {
  Request,
  PaginatedResponse,
  RequestQueryParams,
  RequestAggregation,
  RequestStatus,
  GetRequestByIdResponse,
  UpdateStatusRequest,
  UpdateStatusResponse,
  BulkUpdateStatusRequest,
  BulkUpdateStatusResponse,
  GetStatusHistoryResponse,
  StatusHistoryEntry,
  FilterOptions
} from '../models';
import { environment } from '../../environments/environment';
import { CurrentUserService } from './current-user.service';

/**
 * HTTP access to the requests API. All filtering, sorting and paging is done by the server -
 * this service only builds the query string.
 */
@Injectable({
  providedIn: 'root'
})
export class RequestService {
  private readonly http = inject(HttpClient);
  private readonly currentUser = inject(CurrentUserService);
  private readonly apiUrl = `${environment.apiUrl}/api/requests`;

  /**
   * Get paginated requests with filtering, sorting, and search
   */
  getRequests(params: RequestQueryParams): Observable<PaginatedResponse<Request>> {
    let httpParams = new HttpParams()
      .set('pageNumber', (params.pageNumber || 1).toString())
      .set('pageSize', (params.pageSize || 20).toString())
      .set('sortBy', params.sortBy || 'createdAt')
      .set('sortDescending', (params.sortDescending ?? true).toString());

    const optional: Record<string, string | number | null | undefined> = {
      searchTerm: params.searchTerm,
      status: params.status,
      priority: params.priority,
      organizationName: params.organizationName,
      assignedTo: params.assignedTo,
      createdFrom: params.createdFrom,
      createdTo: params.createdTo
    };

    for (const [key, value] of Object.entries(optional)) {
      if (value !== null && value !== undefined && value !== '') {
        httpParams = httpParams.set(key, value.toString());
      }
    }

    return this.http.get<PaginatedResponse<Request>>(this.apiUrl, { params: httpParams })
      .pipe(
        map(response => ({
          ...response,
          items: response.items.map(item => this.mapRequestDates(item))
        }))
      );
  }

  /**
   * Get a single request by ID
   */
  getRequestById(id: number): Observable<Request> {
    return this.http.get<GetRequestByIdResponse>(`${this.apiUrl}/${id}`)
      .pipe(
        map(response => this.mapRequestDates(response.data!))
      );
  }

  /**
   * Update request status with optimistic concurrency
   */
  updateStatus(id: number, status: RequestStatus, rowVersion: string): Observable<Request> {
    const request: UpdateStatusRequest = { status, rowVersion };
    return this.http.patch<UpdateStatusResponse>(`${this.apiUrl}/${id}/status`, request, { headers: this.currentUser.headers() })
      .pipe(
        map(response => this.mapRequestDates(response.data!))
      );
  }

  /**
   * Update the status of several requests (max 100). Partial success - check each result.
   */
  bulkUpdateStatus(status: RequestStatus, requests: Request[]): Observable<BulkUpdateStatusResponse> {
    const body: BulkUpdateStatusRequest = {
      status,
      items: requests.map(r => ({ id: r.id, rowVersion: r.rowVersion }))
    };
    return this.http.patch<BulkUpdateStatusResponse>(`${this.apiUrl}/status`, body, { headers: this.currentUser.headers() });
  }

  /**
   * Status change history (audit), newest first
   */
  getStatusHistory(id: number): Observable<StatusHistoryEntry[]> {
    return this.http.get<GetStatusHistoryResponse>(`${this.apiUrl}/${id}/history`)
      .pipe(map(response => response.data));
  }

  /**
   * Get aggregated statistics
   */
  getAggregations(): Observable<RequestAggregation> {
    return this.http.get<RequestAggregation>(`${this.apiUrl}/aggregations`);
  }

  /**
   * Distinct organizations / handlers for the filter drop-downs
   */
  getFilterOptions(): Observable<FilterOptions> {
    return this.http.get<FilterOptions>(`${this.apiUrl}/filter-options`);
  }

  private mapRequestDates(item: Request): Request {
    return {
      ...item,
      createdAt: new Date(item.createdAt),
      updatedAt: new Date(item.updatedAt)
    };
  }
}
