import { describe, expect, test } from 'vitest'
import { render, screen } from '@testing-library/react'
import { CardSmall } from './Cards.jsx'
import Vessel from '../models/Vessel.js'
import { plovila } from '../test/handlers.js'

describe('CardSmall', () => {
  test('FE-06: kartica na karti prikazuje podatke plovila i poveznicu samo uz viewButton', () => {
    // Arrange: plovilo u obliku koji koristi karta (Map.jsx pretvara odgovor API-ja u Vessel)
    const plovilo = new Vessel(plovila[0])

    // Act: kartica s gumbom
    const { unmount } = render(<CardSmall vessel={plovilo} viewButton={true} />)

    // Assert: naziv, kapacitet, kabine, ležajevi, model, godina i poveznica na stranicu plovila
    expect(screen.getByText('Morska Vila')).toBeInTheDocument()
    for (const vrijednost of ['8', '3', '6', 'Oceanis 40.1', '2022'])
      expect(screen.getByText(vrijednost)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Pregledaj' })).toHaveAttribute('href', '/vessel/1')
    unmount()

    // Act + Assert: bez viewButton nema poveznice
    render(<CardSmall vessel={plovilo} />)
    expect(screen.queryByRole('link', { name: 'Pregledaj' })).not.toBeInTheDocument()
  })
})
