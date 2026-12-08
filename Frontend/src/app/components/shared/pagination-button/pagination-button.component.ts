import { Component, input, output, HostListener, inject } from '@angular/core';
import { TranslateModule, TranslateService } from '@ngx-translate/core';

@Component({
  selector: 'button[appPaginationButton]',
  standalone: true,
  imports: [TranslateModule],
  template: `{{ labelKey() | translate }}`,
  host: {
    'class': 'btn btn-secondary',
    '[disabled]': 'disabled()',
    '[attr.aria-label]': 'ariaLabel'
  }
})
export class PaginationButtonComponent {
  private readonly translate = inject(TranslateService);

  labelKey = input.required<string>();
  ariaLabelKey = input.required<string>();
  disabled = input<boolean>(false);
  page = input.required<number>();

  pageChange = output<number>();

  get ariaLabel(): string {
    return this.translate.instant(this.ariaLabelKey());
  }

  @HostListener('click')
  onClick(): void {
    if (!this.disabled()) {
      this.pageChange.emit(this.page());
    }
  }
}
