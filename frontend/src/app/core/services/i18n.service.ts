import { DOCUMENT } from '@angular/common';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { AppLang, TRANSLATIONS } from '../i18n/translations';

const LANG_STORAGE_KEY = 'payrollpro.lang';

@Injectable({ providedIn: 'root' })
export class I18nService {
  private readonly doc = inject(DOCUMENT);

  readonly lang = signal<AppLang>(this.readInitialLang());
  readonly isRtl = computed(() => this.lang() === 'ar');
  readonly dir = computed<'ltr' | 'rtl'>(() => (this.isRtl() ? 'rtl' : 'ltr'));

  constructor() {
    effect(() => {
      const currentLang = this.lang();
      const direction = currentLang === 'ar' ? 'rtl' : 'ltr';
      this.doc.documentElement.lang = currentLang;
      this.doc.documentElement.dir = direction;
      try {
        localStorage.setItem(LANG_STORAGE_KEY, currentLang);
      } catch {
        // Ignore storage errors in restricted environments
      }
    });
  }

  setLanguage(lang: AppLang): void {
    this.lang.set(lang);
  }

  toggleLanguage(): void {
    this.lang.update((current) => (current === 'en' ? 'ar' : 'en'));
  }

  t(key: string, params?: Record<string, string | number>): string {
    const dict = TRANSLATIONS[this.lang()];
    let text = dict[key] ?? TRANSLATIONS.en[key] ?? key;
    if (params) {
      for (const [k, v] of Object.entries(params)) {
        text = text.replaceAll(`{${k}}`, String(v));
      }
    }
    return text;
  }

  private readInitialLang(): AppLang {
    try {
      const stored = localStorage.getItem(LANG_STORAGE_KEY);
      return stored === 'ar' ? 'ar' : 'en';
    } catch {
      return 'en';
    }
  }
}

