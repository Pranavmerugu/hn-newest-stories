import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { STORY_QUERY_LIMITS } from '../../../core/constants/app.constants';

/** "Find": free-text title search. Emits on every keystroke; the page debounces. */
@Component({
  selector: 'app-search-box',
  template: `
    <div class="field">
      <label class="field__label" for="story-search">Find in titles</label>
      <div class="field__control">
        <span class="field__icon" aria-hidden="true">⌕</span>
        <input
          id="story-search"
          class="field__input"
          type="search"
          placeholder="e.g. Rust, Show HN, AI…"
          autocomplete="off"
          [attr.maxlength]="maxLength"
          [value]="value()"
          (input)="onInput($event)"
          (keydown.escape)="valueChange.emit('')"
        />
        @if (value()) {
          <button type="button" class="field__clear" aria-label="Clear search" (click)="valueChange.emit('')">×</button>
        }
      </div>
    </div>
  `,
  styleUrl: '../filters.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SearchBox {
  readonly value = input('');

  readonly valueChange = output<string>();

  protected readonly maxLength = STORY_QUERY_LIMITS.maxSearchLength;

  protected onInput(event: Event): void {
    this.valueChange.emit((event.target as HTMLInputElement).value);
  }
}
