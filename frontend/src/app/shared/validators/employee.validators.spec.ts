import { FormControl } from '@angular/forms';
import {
  currentYearMonth,
  nonFutureDateValidator,
  positiveNumberValidator,
  todayIsoDate
} from './employee.validators';

describe('employee.validators', () => {
  it('nonFutureDateValidator should allow today or past dates and reject future dates', () => {
    const validator = nonFutureDateValidator();

    expect(validator(new FormControl('2020-01-15'))).toBeNull();
    expect(validator(new FormControl(todayIsoDate()))).toBeNull();
    expect(validator(new FormControl('2099-12-31'))).toEqual({ futureDate: true });
    expect(validator(new FormControl(''))).toBeNull();
  });

  it('positiveNumberValidator should allow > 0 and reject 0 or negative values', () => {
    const validator = positiveNumberValidator();

    expect(validator(new FormControl(0.01))).toBeNull();
    expect(validator(new FormControl(5000))).toBeNull();
    expect(validator(new FormControl(0))).toEqual({ nonPositive: true });
    expect(validator(new FormControl(-25))).toEqual({ nonPositive: true });
    expect(validator(new FormControl(null))).toBeNull();
  });

  it('currentYearMonth should return YYYY-MM format', () => {
    expect(currentYearMonth()).toMatch(/^\d{4}-\d{2}$/);
  });
});

