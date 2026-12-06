import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/** Placeholder rows shaped like real stories, so the layout doesn't jump when data arrives. */
@Component({
  selector: 'app-story-skeleton',
  template: `
    <ul class="skeleton" aria-hidden="true">
      @for (row of rowIndexes(); track row) {
        <li class="skeleton__row">
          <span class="skeleton__block skeleton__rank"></span>
          <span class="skeleton__lines">
            <span
              class="skeleton__block skeleton__title"
              [style.width.%]="60 + ((row * 17) % 35)"
            ></span>
            <span class="skeleton__block skeleton__meta"></span>
          </span>
        </li>
      }
    </ul>
  `,
  styles: `
    .skeleton {
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .skeleton__row {
      display: grid;
      grid-template-columns: 2.5rem 1fr;
      gap: var(--space-3);
      padding: var(--space-4) 0;
      border-bottom: 1px solid var(--color-border);
    }
    .skeleton__lines {
      display: grid;
      gap: var(--space-2);
    }
    .skeleton__block {
      display: block;
      border-radius: var(--radius-sm);
      background: linear-gradient(
        90deg,
        var(--color-skeleton) 0%,
        var(--color-surface) 50%,
        var(--color-skeleton) 100%
      );
      background-size: 200% 100%;
      animation: shimmer 1.4s ease-in-out infinite;
    }
    .skeleton__rank {
      width: 1.5rem;
      height: 1.25rem;
      justify-self: end;
    }
    .skeleton__title {
      height: 1.25rem;
    }
    .skeleton__meta {
      width: 45%;
      height: 0.85rem;
    }
    @keyframes shimmer {
      from {
        background-position: 200% 0;
      }
      to {
        background-position: -200% 0;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StorySkeleton {
  readonly rows = input.required<number>();

  protected readonly rowIndexes = computed(() => Array.from({ length: this.rows() }, (_, i) => i));
}
