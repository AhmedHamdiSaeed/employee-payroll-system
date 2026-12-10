import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { GuidedTourOverlayComponent } from './shared/components/guided-tour-overlay.component';
import { NavbarComponent } from './shared/components/navbar.component';
import { ToastContainerComponent } from './shared/components/toast-container.component';
import { I18nService } from './core/services/i18n.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    RouterOutlet,
    NavbarComponent,
    ToastContainerComponent,
    GuidedTourOverlayComponent
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-navbar />
    <router-outlet />
    <app-toast-container />
    <app-guided-tour-overlay />
  `
})
export class AppComponent {
  // Instantiate I18nService at root so <html lang/dir> initializes immediately
  private readonly _i18n = inject(I18nService);
}
