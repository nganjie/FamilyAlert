import { ApiError } from '../core/api/api-error';
import { Autosave } from './autosave';

describe('Autosave', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('attend une pause, puis enregistre une seule fois', async () => {
    const save = vi.fn().mockResolvedValue(undefined);
    const autosave = new Autosave(save);

    autosave.touch();
    await vi.advanceTimersByTimeAsync(500);
    autosave.touch();
    await vi.advanceTimersByTimeAsync(500);
    expect(save).not.toHaveBeenCalled();
    expect(autosave.hasUnsaved()).toBe(true);
    await vi.advanceTimersByTimeAsync(500);

    expect(save).toHaveBeenCalledTimes(1);
    expect(autosave.status()).toBe('saved');
    expect(autosave.hasUnsaved()).toBe(false);
  });

  it("n'envoie jamais deux enregistrements en même temps, et n'oublie pas la dernière saisie", async () => {
    const ends: (() => void)[] = [];
    const save = vi.fn(() => new Promise<void>((resolve) => ends.push(resolve)));
    const autosave = new Autosave(save);

    autosave.touch();
    const flushed = autosave.flush();
    autosave.touch();
    await vi.advanceTimersByTimeAsync(2000);
    expect(save).toHaveBeenCalledTimes(1);

    ends[0]();
    await vi.advanceTimersByTimeAsync(0);
    expect(save).toHaveBeenCalledTimes(2);
    ends[1]();
    expect(await flushed).toBe(true);
    expect(autosave.status()).toBe('saved');
  });

  it('réessaie seul après une panne', async () => {
    const save = vi
      .fn()
      .mockRejectedValueOnce(new ApiError('network', 0))
      .mockResolvedValue(undefined);
    const autosave = new Autosave(save);

    autosave.touch();
    expect(await autosave.flush()).toBe(false);
    expect(autosave.status()).toBe('offline');
    await vi.advanceTimersByTimeAsync(5000);

    expect(autosave.status()).toBe('saved');
  });

  it("s'arrête sur un conflit", async () => {
    const save = vi.fn().mockRejectedValue(new ApiError('data.concurrent_update', 409));
    const autosave = new Autosave(save);

    autosave.touch();
    expect(await autosave.flush()).toBe(false);
    autosave.touch();
    await vi.advanceTimersByTimeAsync(10_000);

    expect(save).toHaveBeenCalledTimes(1);
    expect(autosave.isBlocked()).toBe(true);
    expect(autosave.error()).toContain("quelqu'un d'autre");
  });

  it("n'envoie rien tant que la saisie n'est pas valable", async () => {
    const save = vi.fn().mockResolvedValue(undefined);
    const autosave = new Autosave(save);

    autosave.touch(false);
    expect(await autosave.flush()).toBe(false);
    expect(save).not.toHaveBeenCalled();

    autosave.touch();
    expect(await autosave.flush()).toBe(true);
  });
});
