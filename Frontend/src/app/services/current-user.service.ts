import { Injectable, signal } from '@angular/core';
import { HttpHeaders } from '@angular/common/http';

const STORAGE_KEY = 'rms.userName';
const USER_HEADER = 'X-User-Name';

/**
 * The user name written to the audit (ChangedBy). The system has no login yet, so the user
 * types a name in the header; it is sent in the X-User-Name header on every status change.
 */
@Injectable({ providedIn: 'root' })
export class CurrentUserService {
  readonly userName = signal<string>(localStorage.getItem(STORAGE_KEY) ?? '');

  setUserName(name: string): void {
    const trimmed = name.trim();
    this.userName.set(trimmed);
    localStorage.setItem(STORAGE_KEY, trimmed);
  }

  /** Headers to attach to write operations. */
  headers(): HttpHeaders {
    const name = this.userName();
    if (!name) {
      return new HttpHeaders();
    }
    // Encode non-ASCII characters for HTTP header compatibility
    const encodedName = encodeURIComponent(name);
    return new HttpHeaders({ [USER_HEADER]: encodedName });
  }
}
