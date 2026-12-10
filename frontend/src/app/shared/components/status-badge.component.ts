import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { EmployeeStatus } from '../../core/models/employee.models';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @switch (status()) {
      @case ('Active') {
        <span class="badge badge--active">
          <span class="badge__dot" aria-hidden="true"></span>
          Active
        </span>
      }
      @case ('Inactive') {
        <span class="badge badge--inactive">
          <span class="badge__dot" aria-hidden="true"></span>
          Inactive
        </span>
      }
    }
  `,
  styles: [`
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 0.375rem;
      padding: 0.25rem 0.625rem;
      border-radius: 9999px;
      font-size: 0.75rem;
      font-weight: 600;
      letter-spacing: 0.01em;

      &__dot {
        width: 0.4375rem;
        height: 0.4375rem;
        border-radius: 50%;
      }

      &--active {
        background-color: var(--status-active-bg);
        color: var(--status-active-text);

        .badge__dot {
          background-color: var(--status-active-dot);
        }
      }

      &--inactive {
        background-color: var(--status-inactive-bg);
        color: var(--status-inactive-text);

        .badge__dot {
          background-color: var(--status-inactive-dot);
        }
      }
    }
  `]
})
export class StatusBadgeComponent {
  readonly status = input.required<EmployeeStatus>();
}

