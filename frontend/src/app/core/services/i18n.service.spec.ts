import { DOCUMENT } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { I18nService } from './i18n.service';

describe('I18nService', () => {
  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
  });

  afterEach(() => {
    localStorage.clear();
    const doc = TestBed.inject(DOCUMENT);
    doc.documentElement.lang = 'en';
    doc.documentElement.dir = 'ltr';
  });

  it('defaults to English LTR and switches cleanly to Arabic RTL', () => {
    const service = TestBed.inject(I18nService);
    const doc = TestBed.inject(DOCUMENT);
    TestBed.flushEffects();

    expect(service.lang()).toBe('en');
    expect(service.isRtl()).toBeFalse();
    expect(doc.documentElement.lang).toBe('en');
    expect(doc.documentElement.dir).toBe('ltr');
    expect(service.t('guide.explainPage')).toBe('Explain this page');

    service.toggleLanguage();
    TestBed.flushEffects();

    expect(service.lang()).toBe('ar');
    expect(service.isRtl()).toBeTrue();
    expect(doc.documentElement.lang).toBe('ar');
    expect(doc.documentElement.dir).toBe('rtl');
    expect(service.t('guide.explainPage')).toBe('اشرح هذه الصفحة');
  });
});

