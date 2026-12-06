import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** "Per page" picker shown beside the result summary. A native select, so it is keyboard accessible. */
@Component({
  selector: 'app-page-size-select',
  template: `
    <label class="page-size" for="page-size">Per page</label>
    <select id="page-size" class="page-size__select" (change)="onChange($event)">
      @for (option of options(); track option) {
        <option [value]="option" [selected]="option === pageSize()">{{ option }}</option>
      }
    </select>
  `,
  styles: `
    :host {
      display: inline-flex;
      align-items: center;
      gap: var(--space-2);
      font-size: var(--text-sm);
      color: var(--color-muted);
    }

    .page-size__select {
      min-height: 2.25rem;
      padding: 0 var(--space-2);
      border: 1px solid var(--color-border);
      border-radius: var(--radius-sm);
      background: var(--color-surface);
      color: var(--color-text);
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PageSizeSelect {
  readonly pageSize = input.required<number>();
  readonly options = input.required<readonly number[]>();

  readonly pageSizeChange = output<number>();

  protected onChange(event: Event): void {
    this.pageSizeChange.emit(Number((event.target as HTMLSelectElement).value));
  }
}
