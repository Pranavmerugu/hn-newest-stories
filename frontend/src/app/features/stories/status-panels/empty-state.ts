import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

/** Shown when a find/filter matches nothing; offers a one-click way back. */
@Component({
  selector: 'app-empty-state',
  template: `
    <div class="panel">
      <p class="panel__title">No stories found</p>
      <p class="panel__text">{{ description() }}</p>
      @if (hasCriteria()) {
        <button type="button" class="panel__action" (click)="clearCriteria.emit()">Clear search and filters</button>
      }
    </div>
  `,
  styleUrl: './status-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class EmptyState {
  readonly search = input('');
  readonly author = input('');

  readonly clearCriteria = output();

  protected readonly hasCriteria = computed(() => !!this.search() || !!this.author());

  protected readonly description = computed(() => {
    const parts = [
      this.search() ? `titles containing “${this.search()}”` : '',
      this.author() ? `stories by ${this.author()}` : '',
    ].filter(Boolean);

    return parts.length
      ? `There are no ${parts.join(' among ')} in the newest stories right now.`
      : 'There are no new stories right now. Check back shortly.';
  });
}
