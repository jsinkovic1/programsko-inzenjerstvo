import Header from "../components/Header.jsx";
import "../App.css"
import Footer from "../components/Footer.jsx";
import {useEffect, useState} from "react";
import { format } from "date-fns";

const USE_DUMMY_DATA = false; 
//za testing da ne moram ovsiti o backendu, čisto da vidim kako izgleda
//obrši ako radi ofc
const DUMMY_RESERVATIONS = [
    {
        idtermina: 1,
        vrijemeod: "2027-06-10T00:00:00",
        vrijemedo: "2027-06-17T23:59:59",
        status: "POTVRDENA",
        idplovila: 3,
        nazivplovila: "Jadranska Ljepotica",
        idluke: 2,
        nazivluke: "Marina Zadar",
        iznos: 3290,
        brojosoba: 6,
        dodatnaOprema: [
            { idopreme: 1, idtermina: 1, kolicinaopreme: 2, cijenadodatneopreme: 20, nazivopreme: "SUP daska" },
            { idopreme: 4, idtermina: 1, kolicinaopreme: 1, cijenadodatneopreme: 50, nazivopreme: "Oprema za ronjenje" },
        ],
        dodatneUsluge: [
            { idusluge: 2, nazivusluge: "Skiper", cijenausluge: 100 },
        ],
    },
    {
        idtermina: 2,
        vrijemeod: "2027-07-02T00:00:00",
        vrijemedo: "2027-07-04T23:59:59",
        status: "OTKAZANA",
        idplovila: 7,
        nazivplovila: "Sea Breeze",
        idluke: 1,
        nazivluke: "Marina Split",
        iznos: 840,
        brojosoba: 2,
        dodatnaOprema: null,
        dodatneUsluge: null,
    },
    {
        idtermina: 3,
        vrijemeod: "2027-09-01T00:00:00",
        vrijemedo: "2027-09-14T23:59:59",
        status: "ZAHTJEV",
        idplovila: 21,
        nazivplovila: "Luksuzna jahta Dalmatinska Zvijezda Premium Edition",
        idluke: 4,
        nazivluke: "ACI Marina Dubrovnik",
        iznos: 18200,
        brojosoba: 10,
        dodatnaOprema: null,
        dodatneUsluge: null,
    },
    {
        idtermina: 4,
        vrijemeod: "2026-08-01T00:00:00",
        vrijemedo: "2026-08-05T23:59:59",
        status: "ZAVRSENA",
        idplovila: 3,
        nazivplovila: "Jadranska Ljepotica",
        idluke: 2,
        nazivluke: "Marina Zadar",
        iznos: 1800,
        brojosoba: 4,
        dodatnaOprema: null,
        dodatneUsluge: [
            { idusluge: 1, nazivusluge: "Čišćenje plovila", cijenausluge: 60 },
        ],
    },
];

const STATUS_LABELS = {
    ZAHTJEV: "Zahtjev poslan",
    POTVRDENA: "Potvrđena",
    OTKAZANA: "Otkazana",
    ZAVRSENA: "Završena",
    NEDOSTUPAN_TERMIN: "Termin nedostupan",
};

const CANCELLABLE = ["ZAHTJEV", "POTVRDENA"];

export default function Reservations() {
    const [reservations, setReservations] = useState(USE_DUMMY_DATA ? DUMMY_RESERVATIONS : []);

    useEffect(() => {
        if (USE_DUMMY_DATA) return;

        fetch("/api/Reservation/")
            .then(res => (res.ok ? res.json() : []))
            .then(setReservations)
            .catch(() => setReservations([]));
    }, []);

    const handleDelete = async (id) => {
        if (!window.confirm("Jeste li sigurni da želite otkazati rezervaciju?")) return;

        if (!USE_DUMMY_DATA) {
            const response = await fetch(`/api/Reservation/${id}`, { method: "DELETE" });
            if (!response.ok) return;
        }
        // the backend only marks it as cancelled, so do the same here
        setReservations(current =>
            current.map(r => (r.idtermina === id ? { ...r, status: "OTKAZANA" } : r))
        );
    };

    const fmt = (value) => format(new Date(value), "dd.MM.yyyy. HH:mm");

    return (
        <div className={"min-h-screen flex flex-col bg-gray-100"}>
            <Header/>
            <title>Moje rezervacije | Charterly</title>
                    <div className="flex flex-col items-center gap-4 min-h-screen bg-white font-sans text-black p-4">
                        <h1 className="text-2xl font-title font-bold text-navy">Moje rezervacije</h1>

                        {reservations.length === 0 && <p>Nemate rezervacija.</p>}

                        {reservations.map(r => {
                            const cancelled = r.status === "OTKAZANA" || r.status === "NEDOSTUPAN_TERMIN";
                            return (
                                <div
                                    key={r.idtermina}
                                    className={`flex flex-col md:flex-row justify-between items-center w-full md:w-3/4 gap-4 p-4 rounded-md border border-gray-100 text-navy ${cancelled ? "opacity-60" : ""}`}
                                >
                                    <div>
                                        <h2 className="text-xl font-title font-bold">
                                            <a href={`/vessel/${r.idplovila}`}>
                                                {r.nazivplovila ?? `Plovilo #${r.idplovila}`}
                                            </a>
                                        </h2>
                                        <p>{r.nazivluke}</p>
                                        <p>{fmt(r.vrijemeod)} - {fmt(r.vrijemedo)}</p>
                                        <p>Broj osoba: {r.brojosoba}</p>
                                        {r.iznos != null && (
                                            <p className="font-semibold">Ukupno: {r.iznos}€</p>
                                        )}
                                        <p className="text-sm">Status: {STATUS_LABELS[r.status] ?? r.status}</p>

                                        {r.dodatnaOprema?.length > 0 && (
                                            <div className="text-sm mt-1">
                                                <p className="font-semibold">Dodatna oprema:</p>
                                                <ul className="list-disc pl-5">
                                                    {r.dodatnaOprema.map(o => (
                                                        <li key={o.idopreme}>
                                                            {o.nazivopreme} × {o.kolicinaopreme} ({o.cijenadodatneopreme}€ / kom)
                                                        </li>
                                                    ))}
                                                </ul>
                                            </div>
                                        )}

                                        {r.dodatneUsluge?.length > 0 && (
                                            <div className="text-sm mt-1">
                                                <p className="font-semibold">Dodatne usluge:</p>
                                                <ul className="list-disc pl-5">
                                                    {r.dodatneUsluge.map(u => (
                                                        <li key={u.idusluge}>
                                                            {u.nazivusluge} ({u.cijenausluge}€)
                                                        </li>
                                                    ))}
                                                </ul>
                                            </div>
                                        )}
                                    </div>
                                    {CANCELLABLE.includes(r.status) && (
                                        <button
                                            type="button"
                                            className={"button"}
                                            onClick={() => handleDelete(r.idtermina)}
                                        >
                                            Otkaži
                                        </button>
                                    )}
                                </div>
                            );
                        })}
                    </div>

            <Footer/>
        </div>
    );
}