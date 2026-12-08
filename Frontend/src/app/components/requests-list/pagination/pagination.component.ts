import { Component, input, output, inject } from '@angular/core';
import { TranslateModule } from '@ngx-translate/core';
import { PaginationService } from '../../../services/pagination.service';
import { PaginationButtonComponent } from '../../shared/pagination-button/pagination-button.component';

@Component({
  selector: 'app-pagination',
  standalone: true,
  imports: [TranslateModule, PaginationButtonComponent],
  templateUrl: './pagination.component.html',
  styleUrls: ['./pagination.component.scss']
})
export class PaginationComponent {
  private readonly paginationService = inject(PaginationService);

  pageNumber = input.required<number>();
  totalPages = input.required<number>();

  pageChange = output<number>();

  onPageChange(page: number): void {
    if (page >= 1 && page <= this.totalPages()) {
      this.pageChange.emit(page);
    }
  }

  getPageNumbers(): number[] {
    return this.paginationService.calculatePageNumbers(this.pageNumber(), this.totalPages());
  }
}
