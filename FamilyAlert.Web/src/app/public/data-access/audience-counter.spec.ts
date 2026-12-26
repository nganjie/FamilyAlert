import { TestBed } from '@angular/core/testing';
import { toStored, writeSession } from '../../core/auth/session-store';
import { sessionOf } from '../../core/auth/testing';
import { AudienceCounter } from './audience-counter';
import { ReleasesApi } from './releases-api';

describe('AudienceCounter', () => {
  const count = vi.fn();
  let counter: AudienceCounter;

  beforeEach(() => {
    sessionStorage.clear();
    localStorage.clear();
    count.mockReset().mockResolvedValue(undefined);
    TestBed.configureTestingModule({
      providers: [{ provide: ReleasesApi, useValue: { count } }],
    });
    counter = TestBed.inject(AudienceCounter);
  });

  it('compte une consultation par avis et par onglet, et chaque partage', () => {
    counter.view('abc');
    counter.view('abc');
    counter.view('def');
    counter.add('abc', 'link_copy');
    counter.add('abc', 'link_copy');
    expect(count.mock.calls).toEqual([
      ['abc', 'view'],
      ['def', 'view'],
      ['abc', 'link_copy'],
      ['abc', 'link_copy'],
    ]);
  });

  it('ne compte pas une personne connectée', () => {
    writeSession(sessionStorage, toStored(sessionOf('s1')));
    counter.view('abc');
    counter.add('abc', 'whatsapp_share');
    expect(count).not.toHaveBeenCalled();
  });

  it("ne montre rien d'un comptage raté", async () => {
    count.mockRejectedValue(new Error('réseau'));
    expect(() => counter.view('abc')).not.toThrow();
    await Promise.resolve();
  });
});
