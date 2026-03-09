import { FormEvent, useEffect, useState } from 'react';
import { useParams } from 'react-router-dom';
import { cancelBooking, getBooking, updateBooking } from '../api/client';
import type { BookingResponse } from '../api/types';
import { ErrorState } from '../components/ErrorState';
import { LoadingState } from '../components/LoadingState';
import { useTranslation } from 'react-i18next';

export function BookingPage() {
  const { id } = useParams();
  const { t } = useTranslation();
  const [booking, setBooking] = useState<BookingResponse | null>(null);
  const [checkIn, setCheckIn] = useState('');
  const [checkOut, setCheckOut] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    if (!id) return;

    getBooking(Number(id))
      .then((data) => {
        setBooking(data);
        setCheckIn(data.checkIn.slice(0, 10));
        setCheckOut(data.checkOut.slice(0, 10));
      })
      .catch((err) => setError((err as Error).message))
      .finally(() => setLoading(false));
  }, [id]);

  async function onUpdate(event: FormEvent) {
    event.preventDefault();
    if (!id) return;

    if (checkOut <= checkIn) {
      setError(t('search.dateValidation'));
      return;
    }

    try {
      const data = await updateBooking(Number(id), { checkIn, checkOut });
      setBooking(data);
      setError('');
    } catch (err) {
      setError((err as Error).message);
    }
  }

  async function onCancel() {
    if (!id) return;
    try {
      await cancelBooking(Number(id));
      const data = await getBooking(Number(id));
      setBooking(data);
    } catch (err) {
      setError((err as Error).message);
    }
  }

  if (loading) return <LoadingState />;
  if (error && !booking) return <ErrorState message={error} />;
  if (!booking) return <p className="state">{t('booking.notFound')}</p>;

  return (
    <section>
      <h2>{t('booking.title')} #{booking.id}</h2>
      {error && <ErrorState message={error} />}
      <form className="card" onSubmit={onUpdate}>
        <label>
          {t('search.checkIn')}
          <input type="date" value={checkIn} onChange={(e) => setCheckIn(e.target.value)} />
        </label>
        <label>
          {t('search.checkOut')}
          <input type="date" value={checkOut} onChange={(e) => setCheckOut(e.target.value)} />
        </label>
        <p>
          {t('booking.status')}: {booking.status}
        </p>
        <p>
          {t('booking.total')}: ${booking.totalAmount}
        </p>
        <div className="row">
          <button type="submit">{t('booking.update')}</button>
          <button type="button" onClick={onCancel}>
            {t('booking.cancel')}
          </button>
        </div>
      </form>
    </section>
  );
}
