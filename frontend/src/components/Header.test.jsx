import { describe, expect, test } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { server } from '../test/server.js'
import Header from './Header.jsx'

const prijavljen = { mail: 'ana@example.com', uloga: 'KORISNIK' }

describe('Header', () => {
  test('FE-08: neprijavljenom korisniku nudi prijavu i ne ruši se', async () => {
    // Arrange: zadani odgovor /api/auth/me je 401 (test/handlers.js)
    render(<Header />)

    // Assert: poveznica na prijavu; logo vodi na početnu
    expect(await screen.findByRole('link', { name: 'Prijava' })).toHaveAttribute('href', '/login')
    expect(screen.getByRole('link', { name: 'Charterly - početna' })).toHaveAttribute('href', '/')
    expect(screen.queryByRole('button', { name: 'Odjava' })).not.toBeInTheDocument()
  })

  test('FE-09: prijavljenom korisniku prikazuje e-poštu, a odjava ga vraća na „Prijava”', async () => {
    // Arrange: prijavljen korisnik; odjava bilježi da je zahtjev poslan
    let odjavaPoslana = false
    server.use(
      http.get('/api/auth/me', () => HttpResponse.json(prijavljen)),
      http.post('/api/auth/logout', () => {
        odjavaPoslana = true
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const korisnik = userEvent.setup()
    render(<Header />)

    // Assert: e-pošta vodi na profil, ponuđena je odjava
    expect(await screen.findByRole('link', { name: prijavljen.mail })).toHaveAttribute('href', '/profile')

    // Act: odjava
    await korisnik.click(screen.getByRole('button', { name: 'Odjava' }))

    // Assert: poslan je POST /api/auth/logout i ponovno se nudi prijava
    expect(await screen.findByRole('link', { name: 'Prijava' })).toBeInTheDocument()
    expect(odjavaPoslana).toBe(true)
    expect(screen.queryByText(prijavljen.mail)).not.toBeInTheDocument()
  })
})
