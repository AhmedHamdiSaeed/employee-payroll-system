import { ToastService } from './toast.service';

describe('ToastService', () => {
  it('should add and dismiss toast notifications', () => {
    const service = new ToastService();

    service.success('Saved', 'Employee record updated.');
    service.error('Error', 'Validation failed.');

    expect(service.toasts().length).toBe(2);
    expect(service.toasts()[0].variant).toBe('success');
    expect(service.toasts()[1].variant).toBe('error');

    const firstId = service.toasts()[0].id;
    service.dismiss(firstId);

    expect(service.toasts().length).toBe(1);
    expect(service.toasts()[0].title).toBe('Error');
  });
});

