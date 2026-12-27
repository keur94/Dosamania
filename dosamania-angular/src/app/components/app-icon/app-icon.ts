import { Component, ChangeDetectionStrategy, input } from '@angular/core';
import { AppIconName } from '../../services/nav.service';

@Component({
  selector: 'app-icon',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      [attr.width]="size()"
      [attr.height]="size()"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="1.85"
      stroke-linecap="round"
      stroke-linejoin="round"
      [attr.aria-hidden]="decorative() ? 'true' : null"
      [class]="'shrink-0 ' + className()">
      @switch (name()) {
        @case ('brand') {
          <!-- Dosamania dosa & 3-bowl plate mark inspired by dosamania-logo.jpeg -->
          <path d="M5.2 12a6.9 6.9 0 0 1 12.2-4" stroke-width="1.65" />
          <path d="M6.8 16.2a6.9 6.9 0 0 0 11.2-3.6" stroke-width="1.65" />
          <circle cx="7.7" cy="9.9" r="1.75" stroke-width="1.55" />
          <circle cx="11.1" cy="7.5" r="1.75" stroke-width="1.55" />
          <circle cx="15" cy="7.9" r="1.75" stroke-width="1.55" />
          <g transform="rotate(-16 12 13.4)">
            <rect x="2.2" y="10.8" width="19.6" height="5.2" rx="2.1" fill="currentColor" fill-opacity="0.18" stroke-width="1.75" />
            <path d="M7.2 11.1c1.3 1.5 1.3 3.1 0 4.6" stroke-width="1.35" />
            <path d="M16.8 11.1c-1.3 1.5-1.3 3.1 0 4.6" stroke-width="1.35" />
          </g>
        }
        @case ('pos') {
          <rect x="3" y="4" width="18" height="12" rx="2" />
          <path d="M7 20h10" />
          <path d="M12 16v4" />
          <path d="M7 8h4" />
          <path d="M7 12h2" />
          <path d="M14 9h3v3h-3z" />
        }
        @case ('tables') {
          <path d="M4 10h16" />
          <path d="M6 10v8" />
          <path d="M18 10v8" />
          <path d="M12 10v8" />
          <path d="M3 14h3" />
          <path d="M18 14h3" />
          <path d="M7 6h10" />
        }
        @case ('kds') {
          <rect x="3" y="4" width="18" height="14" rx="2" />
          <path d="M8 21h8" />
          <path d="M12 18v3" />
          <path d="M7 9h4" />
          <path d="M7 13h6" />
          <path d="M15 9l2 2 2-2" />
        }
        @case ('admin') {
          <rect x="3" y="3" width="7" height="7" rx="1.5" />
          <rect x="14" y="3" width="7" height="7" rx="1.5" />
          <rect x="3" y="14" width="7" height="7" rx="1.5" />
          <rect x="14" y="14" width="7" height="7" rx="1.5" />
        }
        @case ('dashboard') {
          <path d="M3 13h8V3H3z" />
          <path d="M13 21h8V11h-8z" />
          <path d="M13 3h8v6h-8z" />
          <path d="M3 21h8v-6H3z" />
        }
        @case ('billing') {
          <rect x="2" y="5" width="20" height="14" rx="2" />
          <path d="M2 10h20" />
          <path d="M6 15h4" />
          <path d="M15 15h3" />
        }
        @case ('menu') {
          <path d="M4 6h16" />
          <path d="M4 12h16" />
          <path d="M4 18h10" />
          <circle cx="18" cy="18" r="2" />
        }
        @case ('summary') {
          <path d="M4 20V10" />
          <path d="M10 20V4" />
          <path d="M16 20v-6" />
          <path d="M20 20H2" />
        }
        @case ('users') {
          <circle cx="9" cy="8" r="3.5" />
          <path d="M3 20a6 6 0 0 1 12 0" />
          <path d="M16 11a3 3 0 1 0 0-6" />
          <path d="M21 20a5 5 0 0 0-4-4.9" />
        }
        @case ('search') {
          <circle cx="11" cy="11" r="7" />
          <path d="m20 20-3.5-3.5" />
        }
        @case ('sun') {
          <circle cx="12" cy="12" r="4" />
          <path d="M12 2v2" />
          <path d="M12 20v2" />
          <path d="m4.93 4.93 1.41 1.41" />
          <path d="m17.66 17.66 1.41 1.41" />
          <path d="M2 12h2" />
          <path d="M20 12h2" />
          <path d="m6.34 17.66-1.41 1.41" />
          <path d="m19.07 4.93-1.41 1.41" />
        }
        @case ('moon') {
          <path d="M21 12.79A9 9 0 1 1 11.21 3a7 7 0 0 0 9.79 9.79z" />
        }
        @case ('bell') {
          <path d="M18 8a6 6 0 0 0-12 0c0 7-3 9-3 9h18s-3-2-3-9" />
          <path d="M13.73 21a2 2 0 0 1-3.46 0" />
        }
        @case ('logout') {
          <path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" />
          <polyline points="16 17 21 12 16 7" />
          <line x1="21" y1="12" x2="9" y2="12" />
        }
        @case ('close') {
          <path d="M18 6 6 18" />
          <path d="m6 6 12 12" />
        }
        @case ('chevron-left') {
          <path d="m15 18-6-6 6-6" />
        }
        @case ('chevron-right') {
          <path d="m9 18 6-6-6-6" />
        }
        @case ('panel-left') {
          <rect x="3" y="3" width="18" height="18" rx="2" />
          <path d="M9 3v18" />
        }
        @case ('menu-bars') {
          <path d="M4 6h16" />
          <path d="M4 12h16" />
          <path d="M4 18h16" />
        }
        @case ('clock') {
          <circle cx="12" cy="12" r="9" />
          <path d="M12 7v5l3 2" />
        }
        @case ('branch') {
          <path d="M12 21s-6-5.33-6-10a6 6 0 1 1 12 0c0 4.67-6 10-6 10z" />
          <circle cx="12" cy="11" r="2" />
        }
        @case ('check') {
          <path d="M20 6 9 17l-5-5" />
        }
        @case ('alert') {
          <circle cx="12" cy="12" r="9" />
          <path d="M12 8v4" />
          <path d="M12 16h.01" />
        }
        @case ('keyboard') {
          <rect x="2" y="5" width="20" height="14" rx="2" />
          <path d="M6 10h.01M10 10h.01M14 10h.01M18 10h.01M7 15h10" />
        }
        @case ('qr-code') {
          <rect x="3" y="3" width="7" height="7" rx="1" />
          <rect x="14" y="3" width="7" height="7" rx="1" />
          <rect x="3" y="14" width="7" height="7" rx="1" />
          <path d="M14 14h3v3h-3z" />
          <path d="M20 14v3h-3" />
          <path d="M14 20h3" />
          <path d="M20 20h1" />
        }
      }
    </svg>
  `
})
export class AppIconComponent {
  readonly name = input.required<AppIconName>();
  readonly size = input<number>(20);
  readonly className = input<string>('');
  readonly decorative = input<boolean>(true);
}
