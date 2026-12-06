import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { buildPageWindow } from './page-window';

/** Prev / numbered pages / Next plus a page-size picker. Native buttons, so it is keyboard accessible by default. */
@Component({
  selector: 'app-paginator',
  templateUrl: './paginator.html',
  styleUrl: './paginator.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Paginator {
  readonly page = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly pageSizeOptions = input.required<readonly number[]>();

  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();

  protected readonly items = computed(() => buildPageWindow(this.page(), this.totalPages()));
  protected readonly hasPrevious = computed(() => this.page() > 1);
  protected readonly hasNext = computed(() => this.page() < this.totalPages());

  protected goTo(page: number): void {
    if (page !== this.page() && page >= 1 && page <= this.totalPages()) {
      this.pageChange.emit(page);
    }
  }

  protected onPageSizeChange(event: Event): void {
    this.pageSizeChange.emit(Number((event.target as HTMLSelectElement).value));
  }
}
