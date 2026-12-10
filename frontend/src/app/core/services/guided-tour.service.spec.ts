import { GuidedTourService, TourStep } from './guided-tour.service';

describe('GuidedTourService', () => {
  it('manages spotlight tour steps, banner dismissal, and help topics', () => {
    const service = new GuidedTourService();
    const steps: TourStep[] = [
      { targetId: 'step-1', titleKey: 'a', descriptionKey: 'b', fallbackTitle: 'One', fallbackDescription: 'First' },
      { targetId: 'step-2', titleKey: 'c', descriptionKey: 'd', fallbackTitle: 'Two', fallbackDescription: 'Second' }
    ];

    service.startTour(steps);
    expect(service.isTourOpen()).toBeTrue();
    expect(service.currentIndex()).toBe(0);
    expect(service.currentStep()?.targetId).toBe('step-1');

    service.nextStep();
    expect(service.currentIndex()).toBe(1);

    service.prevStep();
    expect(service.currentIndex()).toBe(0);

    service.nextStep();
    service.nextStep(); // finishes past last step
    expect(service.isTourOpen()).toBeFalse();

    service.dismissBanner('directory');
    expect(service.isBannerDismissed('directory')).toBeTrue();

    service.openHelp({ title: 'Help', tips: ['Tip 1'] });
    expect(service.helpTopic()?.title).toBe('Help');
    service.closeHelp();
    expect(service.helpTopic()).toBeNull();
  });
});

