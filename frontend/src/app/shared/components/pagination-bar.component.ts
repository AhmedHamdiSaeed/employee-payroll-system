import { ChangeDetectionStrategy, Component, inject, input, output } from '@angular/core';
import { I18nService } from '../../core/services/i18n.service';

@Component({
  selector: 'app-pagination-bar',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (totalCount() > 0 || pageNumber() > 1) {
      <footer class="pagination-bar">
        <p class="pagination-bar__meta">
          <strong>{{ itemCount() }}</strong> / <strong>{{ totalCount() }}</strong>
          ({{ pageNumber() }} / {{ totalPages() || 1 }})
        </p>

        <div class="pagination-bar__controls">
          @if (showPageSize()) {
            <select
              class="pagination-bar__size"
              [value]="pageSize()"
              [attr.aria-label]="i18n.t('common.perPage')"
              (change)="pageSizeChange.emit(+$any($event.target).value)">
              @for (opt of pageSizeOptions(); track opt) {
                <option [value]="opt">{{ opt }} / {{ i18n.t('common.perPageShort') }}</option>
              }
            </select>
          }

          <button
            type="button"
            class="btn btn--ghost btn--sm"
            [disabled]="!hasPreviousPage()"
            (click)="pageChange.emit(pageNumber() - 1)">
            {{ i18n.t('common.previous') }}
          </button>

          <button
            type="button"
            class="btn btn--ghost btn--sm"
            [disabled]="!hasNextPage()"
            (click)="pageChange.emit(pageNumber() + 1)">
            {{ i18n.t('common.next') }}
          </button>
        </div>
      </footer>
    }
  `,
  styles: [`
    .pagination-bar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 0.75rem;
      padding: 0.85rem 1rem 0.25rem;
      border-top: 1px solid var(--border-subtle);
      margin-top: 0.5rem;
    }

    .pagination-bar__meta {
      margin: 0;
      font-size: 0.82rem;
      color: var(--text-muted);
    }

    .pagination-bar__controls {
      display: inline-flex;
      align-items: center;
      gap: 0.45rem;
    }

    .pagination-bar__size {
      padding: 0.3rem 0.5rem;
      border: 1px solid var(--border-strong);
      border-radius: var(--radius-sm);
      background: var(--bg-surface);
      color: var(--text-primary);
      font: inherit;
      font-size: 0.8rem;
    }
  `]
})
export class PaginationBarComponent {
  readonly i18n = inject(I18nService);

  readonly pageNumber = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly hasPreviousPage = input.required<boolean>();
  readonly hasNextPage = input.required<boolean>();
  readonly itemCount = input.required<number>();
  readonly showPageSize = input(true);
  readonly pageSizeOptions = input<number[]>([5, 10, 20, 50]);

  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();
}

