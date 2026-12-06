import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** Shown when a search matches nothing; offers a one-click way back. */
@Component({
  selector: 'app-empty-state',
  template: `
    <div class="panel">
      <p class="panel__title">No stories found</p>
      @if (search()) {
        <p class="panel__text">
          No titles in the newest stories contain all of “{{ search() }}”. Try fewer or shorter
          words.
        </p>
        <button type="button" class="panel__action" (click)="clearSearch.emit()">
          Clear search
        </button>
      } @else {
        <p class="panel__text">There are no new stories right now. Check back shortly.</p>
      }
    </div>
  `,
  styleUrl: './status-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyState {
  readonly search = input('');

  readonly clearSearch = output();
}
