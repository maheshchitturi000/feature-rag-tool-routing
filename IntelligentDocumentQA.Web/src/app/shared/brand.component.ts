import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

/** The logo and name. public/favicon.svg is the same mark in fixed colors. */
@Component({
  selector: 'app-brand',
  standalone: true,
  imports: [RouterLink],
  template: `
    <a class="brand" [routerLink]="link()" aria-label="Document Q&amp;A home">
      <span class="brand-mark">
        <svg class="icon" viewBox="0 0 24 24" aria-hidden="true">
          <path d="M8.5 20H6a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h7l5 5v2" />
          <path d="M13 2v5h5M8 11h2" />
          <path d="M13.5 12h6a2 2 0 0 1 2 2v3.5a2 2 0 0 1-2 2h-2.5L14 22v-2.5h-.5a2 2 0 0 1-2-2V14a2 2 0 0 1 2-2z" />
        </svg>
      </span>
      <strong>Document Q&amp;A</strong>
    </a>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BrandComponent {
  readonly link = input('/login');
}
