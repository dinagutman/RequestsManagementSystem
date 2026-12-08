import { Component, DestroyRef, OnInit, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { TranslateModule } from '@ngx-translate/core';
import { Request, StatusHistoryEntry } from '../../models';
import { StatusTranslationKeys, AppError } from '../../core';
import { RequestService } from '../../services/request.service';
import { formatDate } from '../../utils';
import { LoadingSpinnerComponent } from '../shared/loading-spinner/loading-spinner.component';

/** Modal dialog with the status change history (audit) of one request. */
@Component({
  selector: 'app-request-history',
  standalone: true,
  imports: [TranslateModule, LoadingSpinnerComponent],
  templateUrl: './request-history.component.html',
  styleUrls: ['./request-history.component.scss'],
  host: { '(document:keydown.escape)': 'closed.emit()' }
})
export class RequestHistoryComponent implements OnInit {
  private readonly requestService = inject(RequestService);
  private readonly destroyRef = inject(DestroyRef);

  request = input.required<Request>();
  closed = output<void>();

  entries = signal<StatusHistoryEntry[]>([]);
  isLoading = signal(true);
  error = signal<string | null>(null);

  readonly StatusTranslationKeys = StatusTranslationKeys;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.isLoading.set(true);
    this.error.set(null);

    this.requestService.getStatusHistory(this.request().id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: entries => {
          this.entries.set(entries);
          this.isLoading.set(false);
        },
        error: (err: AppError) => {
          this.error.set(err.message);
          this.isLoading.set(false);
        }
      });
  }

  format(value: string): string {
    return formatDate(new Date(value));
  }
}
