import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { App } from '../App';
import i18n from '../i18n';

describe('App core behavior', () => {
  beforeEach(async () => {
    await i18n.changeLanguage('en');
    document.documentElement.dir = 'ltr';
  });

  it('switches to Hebrew and sets RTL direction', async () => {
    render(
      <MemoryRouter>
        <App />
      </MemoryRouter>
    );

    const hebrewButton = screen.getByRole('button', { name: 'HE' });
    await userEvent.click(hebrewButton);

    expect(document.documentElement.dir).toBe('rtl');
    expect(screen.getAllByText('זמינות חדרים').length).toBeGreaterThan(0);
  });

  it('shows date validation error on invalid range', async () => {
    render(
      <MemoryRouter initialEntries={['/search']}>
        <App />
      </MemoryRouter>
    );

    const checkInInput = screen.getByLabelText('Check-in');
    const checkOutInput = screen.getByLabelText('Check-out');
    await userEvent.clear(checkInInput);
    await userEvent.type(checkInInput, '2026-03-02');
    await userEvent.clear(checkOutInput);
    await userEvent.type(checkOutInput, '2026-03-01');

    await userEvent.click(screen.getByRole('button', { name: 'Search' }));

    expect(screen.getByText('Check-out date must be after check-in date')).toBeInTheDocument();
  });
});
