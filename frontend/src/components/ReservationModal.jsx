import { useEffect, useState } from "react";
import { DayPicker } from "react-day-picker";
import { format, differenceInCalendarDays } from "date-fns";
import { hr } from "date-fns/locale";
import "react-day-picker/style.css";

function ReservationModal({ pricePerDay, bookedRanges = [], onClose, onConfirm, capacity }) {
    const [range, setRange] = useState(undefined);
    const [peopleInput, setPeopleInput] = useState("1");
    const people = Number(peopleInput);
    const validPeople = Number.isInteger(people) && people >= 1 && people <= capacity;


    //Zatvori s ESC 
    useEffect(() => {
        const handleKey = (e) => e.key === "Escape" && onClose();
        window.addEventListener("keydown", handleKey);
        return () => window.removeEventListener("keydown", handleKey);
    }, [onClose]);

    const from = range?.from;
    const to = range?.to ?? from;
    const days = from ? differenceInCalendarDays(to, from) + 1 : 0;

    return (
        // z-[2000] keeps the modal above the Leaflet map
        <div
            className="fixed inset-0 z-[2000] flex items-center justify-center bg-black/50 p-4"
            onClick={onClose}
        >
            <div
                role="dialog"
                aria-modal="true"
                aria-label="Odabir datuma rezervacije"
                className="bg-white text-black rounded-xl shadow-xl p-6 max-w-full max-h-[90vh] overflow-auto"
                onClick={(e) => e.stopPropagation()}
            >
                <h2 className="text-xl font-title font-bold text-navy mb-3">Odaberite datum</h2>

                <DayPicker
                    mode="range"
                    selected={range}
                    onSelect={setRange}
                    numberOfMonths={2}
                    disabled={[{ before: new Date() }, ...bookedRanges]}
                    excludeDisabled
                    locale={hr}
                />
                <label className="flex flex-row items-center gap-2 my-2 font-semibold">
                    Broj osoba (najviše {capacity})
                    <input
                        type="number"
                        min={1}
                        max={capacity}
                        value={peopleInput}
                        onChange={(e) => setPeopleInput(e.target.value)}
                        className="text-input"
                    />
                </label>

                <div className="min-h-12 text-navy">
                    {from && (
                        <>
                            <p>
                                {format(from, "dd.MM.yyyy.")} - {format(to, "dd.MM.yyyy.")}
                            </p>
                            <p className="font-semibold">
                                Broj dana: {days}, ukupno: {days * pricePerDay}€
                            </p>
                        </>
                    )}
                </div>

                <div className="flex flex-row justify-evenly mt-2 pt-2 border-t">
                    <button
                        type="button"
                        className="button fill-primary disabled:opacity-50"
                        disabled={!from || !validPeople}
                        onClick={() => onConfirm({ from, to, people})}
                    >
                        Potvrdi
                    </button>
                    <button type="button" className="button" onClick={onClose}>
                        Odustani
                    </button>
                </div>
            </div>
        </div>
    );
}

export default ReservationModal;