import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RootLayout } from './layout';

describe('RootLayout', () => {
  it('renders the shell with navigation', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const fixture = TestBed.createComponent(RootLayout);
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('header')?.textContent).toContain('Fleet Claims');
    expect(el.querySelector('nav')?.textContent).toContain('Report an accident');
    expect(el.querySelector('footer')?.textContent).toContain('fictional');
  });
});
