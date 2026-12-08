import { Component, input, output, HostListener } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';

@Component({
  selector: 'th[appSortableHeader]',
  standalone: true,
  imports: [TranslateModule],
  template: `
    <div class="header-content">
      {{ labelKey() | translate }}
      @if (sortBy() === field()) {
        <span class="sort-indicator">{{ sortDescending() ? '↓' : '↑' }}</span>
      }
    </div>
  `,
  styles: [`
    .header-content {
      display: flex;
      align-items: center;
      gap: 4px;
    }
  `],
  host: {
    'class': 'sortable',
    'style': 'cursor: pointer;'
  }
})
export class SortableHeaderComponent {
  labelKey = input.required<string>();
  field = input.required<string>();
  sortBy = input.required<string>();
  sortDescending = input.required<boolean>();

  sortChange = output<string>();

  @HostListener('click')
  onClick(): void {
    this.sortChange.emit(this.field());
  }
}
