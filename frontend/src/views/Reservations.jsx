import Header from "../components/Header.jsx";
import "../App.css"
import Footer from "../components/Footer.jsx";
import {useEffect, useState} from "react";
import { format,parseISO,addDays } from "date-fns";
import ReservationModal from "../components/ReservationModal.jsx";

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
        dodatnaOprema: [],
        dodatneUsluge: [],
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
        dodatnaOprema: [],
        dodatneUsluge: [],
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
        dodatnaOprema: [],
        dodatneUsluge: [
            { idusluge: 1, nazivusluge: "Čišćenje plovila", cijenausluge: 60 },
        ],
    },
];
const DUMMY_BOATS = {
    3: { kapacitet: 8, dnevnacijenanajma: 450 },
    7: { kapacitet: 4, dnevnacijenanajma: 280 },
    21: { kapacitet: 12, dnevnacijenanajma: 1300 },
};
const DUMMY_BOAT_FALLBACK = { kapacitet: 10, dnevnacijenanajma: 400 };

const DUMMY_OPREMA = [
    { idopreme: 1, nazivOpreme: "SUP daska", cijenaNajma: 20 },
    { idopreme: 2, nazivOpreme: "Kajak (dvosjed)", cijenaNajma: 25 },
    { idopreme: 3, nazivOpreme: "Oprema za snorkeling", cijenaNajma: 10 },
    { idopreme: 4, nazivOpreme: "Oprema za ronjenje", cijenaNajma: 50 },
    { idopreme: 5, nazivOpreme: "Ribolovni štapovi", cijenaNajma: 15 },
    { idopreme: 6, nazivOpreme: "Vanbrodski motor za gumenjak", cijenaNajma: 40 },
    { idopreme: 7, nazivOpreme: "Dječji prsluk", cijenaNajma: 5 },
    { idopreme: 8, nazivOpreme: "Prijenosni hladnjak", cijenaNajma: 12 },
];
const USE_DUMMY_OPREMA = false; // set to false when the backend works
const DUMMY_USLUGE = [
    { idusluge: 1, nazivusluge: "Čišćenje plovila", cijenausluge: 60 },
    { idusluge: 2, nazivusluge: "Skiper", cijenausluge: 100 },
    { idusluge: 3, nazivusluge: "Transfer s aerodroma", cijenausluge: 80 },
    { idusluge: 4, nazivusluge: "Dostava hrane i pića", cijenausluge: 45 },
    { idusluge: 5, nazivusluge: "Kuhar na brodu", cijenausluge: 120 },
    { idusluge: 6, nazivusluge: "Dnevni izlet s vodičem", cijenausluge: 90 },
];
const USE_DUMMY_USLUGE = false;
const STATUS_LABELS = {
    ZAHTJEV: "Zahtjev poslan",
    POTVRDENA: "Potvrđena",
    OTKAZANA: "Otkazana",
    ZAVRSENA: "Završena",
    NEDOSTUPAN_TERMIN: "Termin nedostupan",
};

const CANCELLABLE = ["ZAHTJEV", "POTVRDENA"];

// Izmjena je dopuštena samo za zahtjeve i najkasnije 24 sata prije početka najma (kao na poslužitelju)
const isEditable = (r) => r.status === "ZAHTJEV" && new Date(r.vrijemeod) - new Date() > 24 * 60 * 60 * 1000;

const USE_DUMMY_NEDOSTUPNO = false; // set to false when the backend works

// Same shape as GET /api/plovilo/{id}/nedostupan, placed around the reservation being edited
const dummyNedostupno = (r) => {
    const d = (n, base) => format(addDays(new Date(base), n), "yyyy-MM-dd");
    return [
        { vrijemeOd: d(-9, r.vrijemeod), vrijemeDo: d(-4, r.vrijemeod) },  // someone else, just before
        { vrijemeOd: d(0, r.vrijemeod),  vrijemeDo: d(0, r.vrijemedo)  },  // the reservation's own days
        { vrijemeOd: d(5, r.vrijemedo),  vrijemeDo: d(9, r.vrijemedo)  },  // someone else, just after
    ];
};

// /nedostupan also contains this reservation's own days, so drop that range or it blocks editing
const withoutOwn = (periods, r) =>
    periods.filter(p => !(p.vrijemeOd === r.vrijemeod.slice(0, 10) && p.vrijemeDo === r.vrijemedo.slice(0, 10)));

const toRanges = (periods) =>
    periods.map(p => ({ from: parseISO(p.vrijemeOd), to: parseISO(p.vrijemeDo) }));

export default function Reservations() {
    const [reservations, setReservations] = useState(USE_DUMMY_DATA ? DUMMY_RESERVATIONS : []);
    const [editing, setEditing] = useState(null); // { reservation, boat } | null
    const [message, setMessage] = useState("");

    const [oprema, setOprema] = useState(USE_DUMMY_OPREMA ? DUMMY_OPREMA : []);
    const [usluge, setUsluge] = useState(USE_DUMMY_USLUGE ? DUMMY_USLUGE : []);

    const loadReservations = () => {
            if (USE_DUMMY_DATA) return;
    
            fetch("/api/Reservation/")
                .then(res => (res.ok ? res.json() : []))
                .then(setReservations)
                .catch(() => setReservations([]));
        };
    useEffect(() => {
        loadReservations();
        if (!USE_DUMMY_OPREMA) {
            fetch("/api/oprema")
                .then(response => (response.ok ? response.json() : []))
                .then(setOprema)
                .catch(() => setOprema([]));
        }
        if (!USE_DUMMY_USLUGE) {
            fetch("/api/usluge")
                .then(response => (response.ok ? response.json() : []))
                .then(setUsluge)
                .catch(() => setUsluge([]));
        }
    }, []);

    const handleDelete = async (id) => {
        if (!window.confirm("Jeste li sigurni da želite otkazati rezervaciju?")) return;
        setMessage("");

        if (!USE_DUMMY_DATA) {
            try {
                const response = await fetch(`/api/Reservation/${id}`, { method: "DELETE" });
                if (!response.ok) {
                    setMessage(`Otkazivanje nije uspjelo: ${await response.text()}`);
                    return;
                }
            } catch (error) {
                console.error("Greška otkazivanja rezervacije: ", error);
                setMessage("Poslužitelj nije dostupan.");
                return;
            }
        }
        setMessage("Rezervacija je otkazana.");
        // the backend only marks it as cancelled, so do the same here
        setReservations(current =>
            current.map(r => (r.idtermina === id ? { ...r, status: "OTKAZANA" } : r))
        );
    };
    // Modal treba kapacitet i cijenu plovila, a rezervacija ih ne sadrži pa ih dohvaćamo
    const openEdit = async (r) => {
        setMessage("");
 
        let boat;
        let periods = [];
        if (USE_DUMMY_DATA) {
            boat = DUMMY_BOATS[r.idplovila] ?? DUMMY_BOAT_FALLBACK;
        }
        else {
            try {
                const response = await fetch(`/api/plovilo/${r.idplovila}`);
                if (!response.ok) throw new Error(`HTTP ${response.status}`);
                boat = await response.json();
            } catch (error) {
                console.error("Greška dohvaćanje plovila: ", error);
                setMessage("Nije moguće učitati podatke o plovilu.");
                return;
            }
        }

        if (USE_DUMMY_NEDOSTUPNO) {
                periods = dummyNedostupno(r);
        }
        else {
            try {
                const response = await fetch(`/api/plovilo/${r.idplovila}/nedostupan`);
                if (response.ok) {
                    const data = await response.json();
                    periods = Array.isArray(data) ? data : [];
                }
            } catch (error) {
                console.error("Greška dohvaćanje zauzetih termina: ", error);
            }
        }
 
        setEditing({ reservation: r, boat, bookedRanges: toRanges(withoutOwn(periods, r)) });
    };
 
    const handleEdit = async ({ from, to, people, quantities, mojeUsluge }) => {
        const r = editing.reservation;
        setEditing(null);
 
        const vrijemeod = `${format(from, "yyyy-MM-dd")}T00:00:00`;
        const vrijemedo = `${format(to, "yyyy-MM-dd")}T23:59:59`;
 
        const mojaoprema = (oprema ?? [])
            .filter(o => (quantities[o.idopreme] ?? 0) > 0)
            .map(o => ({ idopreme: o.idopreme, kolicinaopreme: quantities[o.idopreme] }));
        if (!USE_DUMMY_DATA) {
            try {
                const response = await fetch(`/api/Reservation/editreservation/${r.idtermina}`, {
                    method: "PUT",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ 
                        brojosoba: r.brojosoba===people ? null : people,
                        vrijemeod: r.vrijemeod===vrijemeod ? null : vrijemeod, 
                        vrijemedo: r.vrijemedo===vrijemedo ? null : vrijemedo,
                        dodatnaOprema:mojaoprema,
                        dodatneUsluge:mojeUsluge
                    }),
                });
                if (!response.ok) {
                    setMessage(`Izmjena nije uspjela: ${await response.text()}`);
                    return;
                }
            } catch (error) {
                console.error("Greška izmjena rezervacije: ", error);
                setMessage("Poslužitelj nije dostupan.");
                return;
            }
            loadReservations(); // prikaži stanje iz baze
        } else {

            setReservations(current =>
                current.map(x =>
                    x.idtermina === r.idtermina ? { ...x, brojosoba: people, vrijemeod, vrijemedo,
                        dodatnaOprema:mojaoprema, 
                        dodatneUsluge:mojeUsluge} : x
                )
            );
        }
 
        setMessage("Rezervacija je izmijenjena.");
    };

    const fmt = (value) => format(new Date(value), "dd.MM.yyyy. HH:mm");
    const opremaById = Object.fromEntries((oprema ?? []).map(o => [o.idopreme, o]));
    const uslugeById = Object.fromEntries((usluge ?? []).map(u => [u.idusluge, u]));
    return (
        <div className={"min-h-screen flex flex-col bg-gray-100"}>
            <Header/>
            <title>Moje rezervacije | Charterly</title>
                    <div className="flex flex-col items-center gap-4 min-h-screen bg-white font-sans text-black p-4">
                        <h1 className="text-2xl font-title font-bold text-navy">Moje rezervacije</h1>
                        {message && <p role="status" className="text-navy">{message}</p>}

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
                                                    {r.dodatnaOprema.map(o => {
                                                        const cat = opremaById[o.idopreme];
                                                        return (
                                                            <li key={o.idopreme}>
                                                                {o.nazivopreme ?? cat?.nazivOpreme} × {o.kolicinaopreme} (
                                                                {o.cijenadodatneopreme ?? cat?.cijenaNajma}€ / kom)
                                                            </li>
                                                        );
                                                    })}
                                                </ul>
                                            </div>
                                        )}
                                        
                                        {r.dodatneUsluge?.length > 0 && (
                                            <div className="text-sm mt-1">
                                                <p className="font-semibold">Dodatne usluge:</p>
                                                <ul className="list-disc pl-5">
                                                    {r.dodatneUsluge.map(u => {
                                                        // after a dummy edit this is a plain ID, from the server it is an object
                                                        const id = typeof u === "object" ? u.idusluge : u;
                                                        const usl = typeof u === "object" ? u : uslugeById[id];
                                                        return (
                                                            <li key={id}>
                                                                {usl?.nazivusluge} ({usl?.cijenausluge}€)
                                                            </li>
                                                        );
                                                    })}
                                                </ul>
                                            </div>
                                        )}
                                    </div>
                                    <div className="flex flex-row gap-2">
                                    {isEditable(r) && (
                                            <button
                                                type="button"
                                                className={"button fill-primary"}
                                                onClick={() => openEdit(r)}
                                            >
                                                Uredi
                                            </button>
                                        )}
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
                                </div>
                            );
                        })}
                    </div>
            {editing && (
                <ReservationModal
                    mode="edit"
                    boatId={editing.reservation.idplovila}
                    bookedRanges={editing.bookedRanges}
                    pricePerDay={editing.boat.dnevnacijenanajma}
                    capacity={editing.boat.kapacitet}
                    initialRange={{
                        from: new Date(editing.reservation.vrijemeod),
                        to: new Date(editing.reservation.vrijemedo),
                    }}
                    initialPeople={editing.reservation.brojosoba}
                    oprema={oprema} 
                    usluge={usluge}
                    onClose={() => setEditing(null)}
                    onConfirm={handleEdit}
                    pocOprema={Object.fromEntries(editing.reservation.dodatnaOprema.map(o => [o.idopreme,o.kolicinaopreme]))}
                    pocUsluge={editing.reservation.dodatneUsluge.map(u => u.idusluge)}
                />
            )}

            <Footer/>
        </div>
    );
}