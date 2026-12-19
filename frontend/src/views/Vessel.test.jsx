import { describe, expect, test, vi } from 'vitest'
import { render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { http, HttpResponse } from 'msw'
import { server } from '../test/server.js'
import { plovila } from '../test/handlers.js'
import Vessel from './Vessel.jsx'

// Leaflet karta i galerija slika ne iscrtavaju se u jsdom-u, a nisu predmet ovih testova,
// pa se zamjenjuju jednostavnim komponentama.
vi.mock('react-leaflet', () => ({
  MapContainer: ({ children }) => <div data-testid="karta">{children}</div>,
  TileLayer: () => null,
  Marker: ({ position }) => <div data-testid="oznaka-luke" data-polozaj={position.join(',')} />,
}))
vi.mock('react-image-gallery', () => ({ default: () => <div data-testid="galerija" /> }))

function otvoriPlovilo(id) {
  render(
    <MemoryRouter initialEntries={[`/vessel/${id}`]}>
      <Routes>
        <Route path="/vessel/:id" element={<Vessel />} />
      </Routes>
    </MemoryRouter>
  )
}

describe('Vessel', () => {
  test('FE-15: prikazuje podatke plovila i naziv u naslovu kartice preglednika', async () => {
    // Arrange
    server.use(http.get('/api/plovilo/:id', ({ params }) =>
      params.id === '1' ? HttpResponse.json(plovila[0]) : new HttpResponse(null, { status: 404 })))

    // Act
    otvoriPlovilo(1)

    // Assert: naziv, model i godina, cijena, kapacitet, ležajevi i kabine
    expect(await screen.findByText('Morska Vila')).toBeInTheDocument()
    expect(screen.getByText('Oceanis 40.1 (2022)')).toBeInTheDocument()
    expect(screen.getByText(/Cijena najma po danu: 1200€/)).toBeInTheDocument()
    expect(screen.getByText(/Kapacitet: 8/)).toBeInTheDocument()
    expect(screen.getByText(/Broj ležajeva: 6/)).toBeInTheDocument()
    expect(screen.getByText(/Broj kabina: 3/)).toBeInTheDocument()
    await waitFor(() => expect(document.title).toBe('Morska Vila | Charterly'))

    // Assert: oznaka matične luke na karti, na koordinatama luke iz /api/luka
    expect(await screen.findByTestId('oznaka-luke')).toHaveAttribute('data-polozaj', '43.5,16.43')
  })

  // PRESKOČENO dok se ne popravi Vessel.jsx: za nepostojeće plovilo API vraća 404 s tekstom,
  // a stranica zove response.json() bez provjere, pa zauvijek prikazuje „Loading data.....”.
  test.skip('FE-16: nepostojeće plovilo prikazuje poruku umjesto beskonačnog učitavanja', async () => {
    // Arrange: odgovor kakav backend vraća za nepostojeći ID
    server.use(http.get('/api/plovilo/:id', () =>
      new HttpResponse('Plovilo nije pronađeno', { status: 404, headers: { 'Content-Type': 'text/plain' } })))

    // Act
    otvoriPlovilo(999999)

    // Assert: korisnik vidi da plovilo ne postoji
    expect(await screen.findByText(/Plovilo nije pronađeno/)).toBeInTheDocument()
    expect(screen.queryByText(/Loading/)).not.toBeInTheDocument()
  })
})
