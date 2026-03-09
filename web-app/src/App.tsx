import { Link, Navigate, Route, Routes } from 'react-router-dom';
import { SearchPage } from './pages/SearchPage';
import { BookingPage } from './pages/BookingPage';
import { GuestDashboardPage } from './pages/GuestDashboardPage';
import { useTranslation } from 'react-i18next';

export function App() {
  const { i18n, t } = useTranslation();

  const switchLanguage = (lang: 'en' | 'he') => {
    i18n.changeLanguage(lang);
    document.documentElement.dir = lang === 'he' ? 'rtl' : 'ltr';
    document.documentElement.lang = lang;
  };

  return (
    <div className="app-shell">
      <header className="topbar">
        <h1>{t('appTitle')}</h1>
        <div className="actions">
          <button onClick={() => switchLanguage('en')}>EN</button>
          <button onClick={() => switchLanguage('he')}>HE</button>
        </div>
      </header>
      <nav className="nav">
        <Link to="/search">{t('search.title')}</Link>
        <Link to="/guest/1">{t('guest.title')}</Link>
      </nav>
      <main>
        <Routes>
          <Route path="/" element={<Navigate to="/search" replace />} />
          <Route path="/search" element={<SearchPage />} />
          <Route path="/booking/:id" element={<BookingPage />} />
          <Route path="/guest/:id" element={<GuestDashboardPage />} />
        </Routes>
      </main>
    </div>
  );
}
