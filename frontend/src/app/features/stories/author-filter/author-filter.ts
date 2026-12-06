import { ChangeDetectionStrategy, Component, input, output, signal } from '@angular/core';
import { STORY_QUERY_LIMITS } from '../../../core/constants/app.constants';

/**
 * "Filter": narrows to one author (exact match, ADR-014). Suggestions come from a native <datalist>;
 * the filter applies on Enter or the Apply button, not while typing, so partial names don't flicker
 * results. When active, it renders as a removable chip.
 */
@Component({
  selector: 'app-author-filter',
  template: `
    <div class="field">
      <label class="field__label" [attr.for]="selected() ? null : 'author-filter'">Filter by author</label>
      @if (selected(); as author) {
        <div class="chip">
          <span>by <strong>{{ author }}</strong></span>
          <button type="button" class="chip__remove" [attr.aria-label]="'Remove author filter ' + author" (click)="cleared.emit()">
            ×
          </button>
        </div>
      } @else {
        <form class="field__control" (submit)="apply($event)">
          <span class="field__icon" aria-hidden="true">@</span>
          <input
            id="author-filter"
            class="field__input"
            list="author-options"
            placeholder="username"
            autocomplete="off"
            [attr.maxlength]="maxLength"
            [value]="draft()"
            (input)="onInput($event)"
          />
          <datalist id="author-options">
            @for (author of authors(); track author) {
              <option [value]="author"></option>
            }
          </datalist>
          <button type="submit" class="field__apply" [disabled]="!draft().trim()">Apply</button>
        </form>
      }
    </div>
  `,
  styleUrl: '../filters.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuthorFilter {
  readonly authors = input<string[]>([]);
  readonly selected = input('');

  readonly authorSelected = output<string>();
  readonly cleared = output();

  protected readonly draft = signal('');
  protected readonly maxLength = STORY_QUERY_LIMITS.maxAuthorLength;

  protected onInput(event: Event): void {
    this.draft.set((event.target as HTMLInputElement).value);
  }

  protected apply(event: Event): void {
    event.preventDefault();
    const author = this.draft().trim();
    if (author) {
      this.authorSelected.emit(author);
      this.draft.set('');
    }
  }
}
