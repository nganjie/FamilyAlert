import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app-routing-module';

describe('Routes des trois espaces', () => {
  it.each([
    ['/', 'FamilyAlert'],
    ['/espace', 'Espace établissement'],
    ['/superadmin', 'Administration de la plateforme'],
    ['/adresse-inconnue', 'FamilyAlert'],
  ])('%s affiche « %s »', async (url, title) => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
    const harness = await RouterTestingHarness.create(url);
    expect(harness.routeNativeElement?.querySelector('h1')?.textContent).toBe(title);
  });
});
