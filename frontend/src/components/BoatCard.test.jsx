import { describe, expect, test } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import BoatCard from './BoatCard.jsx'
import { plovila } from '../test/handlers.js'

describe('BoatCard', () => {
  test('FE-01: prikazuje podatke plovila i naziv luke', () => {
    render(<MemoryRouter><BoatCard boat={plovila[0]} harborName="ACI marina Split" /></MemoryRouter>)

    expect(screen.getByText('Morska Vila')).toBeInTheDocument()
    expect(screen.getByText('ACI marina Split')).toBeInTheDocument()
    expect(screen.getByText(/1200 €/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Rezerviraj' })).toBeInTheDocument()
  })

  test('FE-07: klik na „Rezerviraj” otvara stranicu tog plovila', async () => {
    // Arrange: usmjerivač s početnom stranicom i stranicom plovila (umjesto prave stranice samo oznaka)
    const korisnik = userEvent.setup()
    render(
      <MemoryRouter initialEntries={['/']}>
        <Routes>
          <Route path="/" element={<BoatCard boat={plovila[0]} harborName="ACI marina Split" />} />
          <Route path="/vessel/:id" element={<p>Stranica plovila</p>} />
        </Routes>
      </MemoryRouter>
    )

    // Act
    await korisnik.click(screen.getByRole('button', { name: 'Rezerviraj' }))

    // Assert: otvorena je ruta /vessel/:id
    expect(await screen.findByText('Stranica plovila')).toBeInTheDocument()
  })
})
