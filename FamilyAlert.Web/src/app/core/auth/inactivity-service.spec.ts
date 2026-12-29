import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth-service';
import { InactivityService } from './inactivity-service';
import { StoredSession } from './session-store';

const MINUTE = 60_000;

describe('InactivityService', () => {
  const current = signal<StoredSession | null>(null);
  const auth = { current, expire: vi.fn(), renew: vi.fn() };
  let service: InactivityService;

  const open = (minutes: number, maxMinutes = 720) =>
    current.set({
      token: 'x',
      expiresAt: Date.now() + minutes * MINUTE,
      maxExpiresAt: Date.now() + maxMinutes * MINUTE,
    });
  const act = () => document.dispatchEvent(new Event('keydown'));

  beforeEach(() => {
    vi.useFakeTimers();
    auth.expire.mockReset();
    auth.renew.mockReset().mockImplementation(() => {
      open(60);
      return Promise.resolve();
    });
    TestBed.configureTestingModule({
      providers: [InactivityService, { provide: AuthService, useValue: auth }],
    });
    open(60);
    service = TestBed.inject(InactivityService);
  });

  afterEach(() => vi.useRealTimers());

  it('sans activité, prévient puis ferme la session', () => {
    vi.advanceTimersByTime(57 * MINUTE);
    expect(service.isEnding()).toBe(false);
    vi.advanceTimersByTime(1.5 * MINUTE);
    expect(service.isEnding()).toBe(true);
    expect(auth.expire).not.toHaveBeenCalled();
    vi.advanceTimersByTime(2 * MINUTE);
    expect(auth.expire).toHaveBeenCalled();
    expect(auth.renew).not.toHaveBeenCalled();
  });

  it('avec activité, renouvelle au plus toutes les 5 minutes', () => {
    for (let i = 0; i < 12; i++) {
      act();
      vi.advanceTimersByTime(MINUTE);
    }

    expect(auth.renew).toHaveBeenCalledTimes(2);
  });

  it("une activité pendant l'avertissement prolonge la session", () => {
    vi.advanceTimersByTime(59 * MINUTE);
    act();
    vi.advanceTimersByTime(10_000);
    expect(auth.renew).toHaveBeenCalledTimes(1);
    expect(service.isEnding()).toBe(false);
  });

  it('ne renouvelle pas une session arrivée à sa durée maximale', () => {
    open(10, 10);
    expect(service.isFinal()).toBe(true);
    act();
    vi.advanceTimersByTime(9 * MINUTE);
    expect(auth.renew).not.toHaveBeenCalled();
  });
});
