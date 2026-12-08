import { Injectable } from '@angular/core';
import { Subject } from 'rxjs';

/**
 * Lets components react to data changes made elsewhere (e.g. the aggregations panel
 * reloads after a status change in the table) without knowing about each other.
 */
@Injectable({ providedIn: 'root' })
export class RequestEventsService {
  private readonly statusChangedSubject = new Subject<void>();

  readonly statusChanged$ = this.statusChangedSubject.asObservable();

  notifyStatusChanged(): void {
    this.statusChangedSubject.next();
  }
}
