import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { STORY_QUERY_LIMITS } from '../../../core/constants/app.constants';

/**
 * Free-text title search with no syntax: the API matches titles containing every typed word, whole or
 * partial. Emits on every keystroke; the page debounces.
 */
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
          placeholder="e.g. rust, show hn, open source db…"
          aria-describedby="story-search-hint"
          autocomplete="off"
          [attr.maxlength]="maxLength"
          [value]="value()"
          (input)="onInput($event)"
          (keydown.escape)="valueChange.emit('')"
        />
        @if (value()) {
          <button
            type="button"
            class="field__clear"
            aria-label="Clear search"
            (click)="valueChange.emit('')"
          >
            ×
          </button>
        }
      </div>
      <p id="story-search-hint" class="field__hint">
        Matches titles containing all your words, in any order. Part of a word works too.
      </p>
    </div>
  `,
  styleUrl: './search-box.scss',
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
