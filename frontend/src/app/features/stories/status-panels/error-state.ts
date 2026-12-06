import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

@Component({
  selector: 'app-error-state',
  template: `
    <div class="panel panel--error" role="alert">
      <p class="panel__title">Couldn't load stories</p>
      <p class="panel__text">{{ message() }}</p>
      <button type="button" class="panel__action" (click)="retry.emit()">Try again</button>
    </div>
  `,
  styleUrl: './status-panel.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ErrorState {
  readonly message = input.required<string>();

  readonly retry = output();
}
