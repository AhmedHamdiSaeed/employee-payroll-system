import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { I18nService } from '../../core/services/i18n.service';
import { ChangePasswordModalComponent } from './change-password-modal.component';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, ChangePasswordModalComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (authService.isAuthenticated()) {
      <header class="topbar">
        <div class="topbar__inner">
          <div class="topbar__brand-group">
            <a [routerLink]="authService.getDefaultRoute()" class="brand">
              <span class="brand__mark" aria-hidden="true">P</span>
              <span class="brand__text">
                <strong>{{ i18n.t('brand.name') }}</strong>
                <small>{{ i18n.t('brand.tagline') }}</small>
              </span>
            </a>

            <nav class="nav" aria-label="Primary navigation">
              @if (authService.isStaff()) {
                @if (authService.isHr()) {
                  <a routerLink="/employees" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.directory') }}
                  </a>
                  <a routerLink="/organization" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.organization') }}
                  </a>
                }
                @if (authService.isPayrollOperator()) {
                  <a routerLink="/import" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.import') }}
                  </a>
                  <a routerLink="/loans" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.loans') }}
                  </a>
                }
                @if (authService.isLeaveApprover()) {
                  <a routerLink="/leaves" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.leaves') }}
                  </a>
                }
                @if (authService.isHr()) {
                  <a routerLink="/assets-docs" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.assetsDocs') }}
                  </a>
                }
                @if (authService.isPayrollOperator() || authService.isPayrollApprover()) {
                  <a routerLink="/analytics" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.analytics') }}
                  </a>
                  <a routerLink="/payroll-runs" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.payrollRuns') }}
                  </a>
                }
                @if (authService.isHr()) {
                  <a routerLink="/settings" routerLinkActive="nav__link--active" class="nav__link">
                    {{ i18n.t('nav.settings') }}
                  </a>
                }
              } @else {
                @if (authService.employeeId(); as empId) {
                  <a
                    [routerLink]="['/employees', empId, 'payslip']"
                    routerLinkActive="nav__link--active"
                    class="nav__link">
                    {{ i18n.t('nav.myPayslip') }}
                  </a>
                }
                <a routerLink="/leaves" routerLinkActive="nav__link--active" class="nav__link">
                  {{ i18n.t('nav.leaves') }}
                </a>
                <a routerLink="/loans" routerLinkActive="nav__link--active" class="nav__link">
                  {{ i18n.t('nav.loans') }}
                </a>
                <a routerLink="/assets-docs" routerLinkActive="nav__link--active" class="nav__link">
                  {{ i18n.t('nav.assetsDocs') }}
                </a>
              }
            </nav>
          </div>

          @if (authService.currentUser(); as user) {
            <div class="topbar__user">
              <button
                type="button"
                class="btn btn--ghost btn--sm lang-btn"
                (click)="i18n.toggleLanguage()">
                {{ i18n.t('nav.langSwitch') }}
              </button>

              <div class="user-chip">
                <span class="user-chip__name">{{ user.fullName }}</span>
                <span class="user-chip__role" [class.user-chip__role--hr]="user.role === 'HR'">
                  {{ user.role }}
                </span>
              </div>

              <button type="button" class="btn btn--ghost btn--sm" (click)="passwordModalOpen.set(true)">
                {{ i18n.t('nav.changePassword') }}
              </button>

              <button type="button" class="btn btn--ghost btn--sm" (click)="authService.logout()">
                {{ i18n.t('nav.signOut') }}
              </button>
            </div>
          }
        </div>
      </header>
    }

    @if (passwordModalOpen()) {
      <app-change-password-modal (closed)="passwordModalOpen.set(false)" />
    }
  `,
  styles: [`
    .topbar {
      background: var(--bg-surface);
      border-bottom: 1px solid var(--border-subtle);
      position: sticky;
      top: 0;
      z-index: 100;

      &__inner {
        max-width: 1280px;
        margin: 0 auto;
        padding: 0.75rem 1.5rem;
        display: flex;
        align-items: center;
        justify-content: space-between;
        flex-wrap: wrap;
        gap: 0.75rem;
      }

      &__brand-group {
        display: flex;
        align-items: center;
        flex-wrap: wrap;
        gap: 1.5rem;
      }

      &__user {
        display: flex;
        align-items: center;
        flex-wrap: wrap;
        gap: 0.55rem;
      }
    }

    .brand {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      text-decoration: none;
      color: var(--text-primary);

      &__mark {
        width: 2.25rem;
        height: 2.25rem;
        border-radius: var(--radius-md);
        background: linear-gradient(135deg, var(--accent-primary), var(--accent-secondary));
        color: #fff;
        display: grid;
        place-items: center;
        font-weight: 700;
        font-size: 1.05rem;
      }

      &__text {
        display: flex;
        flex-direction: column;
        line-height: 1.15;

        strong { font-size: 1rem; letter-spacing: -0.01em; }
        small { font-size: 0.72rem; color: var(--text-muted); }
      }
    }

    .nav {
      display: flex;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.35rem;

      &__link {
        padding: 0.42rem 0.75rem;
        border-radius: var(--radius-sm);
        text-decoration: none;
        font-size: 0.85rem;
        font-weight: 500;
        color: var(--text-secondary);
        transition: background-color 0.15s ease, color 0.15s ease;

        &:hover {
          background: var(--bg-muted);
          color: var(--text-primary);
        }

        &--active {
          background: var(--accent-soft);
          color: var(--accent-primary);
          font-weight: 600;
        }
      }
    }

    .user-chip {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      font-size: 0.85rem;

      &__name {
        color: var(--text-primary);
        font-weight: 500;
      }

      &__role {
        padding: 0.15rem 0.5rem;
        border-radius: 9999px;
        font-size: 0.7rem;
        font-weight: 700;
        letter-spacing: 0.04em;
        background: var(--bg-muted);
        color: var(--text-secondary);

        &--hr {
          background: var(--accent-soft);
          color: var(--accent-primary);
        }
      }
    }

    @media (max-width: 780px) {
      .topbar__inner { padding: 0.75rem 1rem; }
      .user-chip__name { display: none; }
      .brand__text small { display: none; }
    }

    @media print {
      .topbar { display: none; }
    }
  `]
})
export class NavbarComponent {
  readonly authService = inject(AuthService);
  readonly i18n = inject(I18nService);
  readonly passwordModalOpen = signal(false);
}
