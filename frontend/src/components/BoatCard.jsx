import { useNavigate } from 'react-router-dom';
import placeholder from "../assets/placeholder.svg";
import "./BoatCard.css";

function BoatCard({ boat, harborName, isHome = false, days=null }) {
    const navigate = useNavigate();
    const cardClass = `boat-card ${!isHome ? 'is-home' : ''}`;

    const dailyPrice = Number(boat["dnevnacijenanajma"]) || 0;
    const hasSelectedDays = days > 0;
    const totalPrice = hasSelectedDays ? dailyPrice * days : dailyPrice;

    return (
        <div className={cardClass}>
            {/* prvi stupac */}
            <img src={placeholder} alt="boat" className="boat-card-image" />
            
            {/* drugi stupac */}
            <div className="boat-card-content">
                <div>
                    <h1 className="hover:text-blue-950 hover:cursor-pointer text-navy font-title text-[clamp(16px,2vw,22px)] font-bold">
                        <a href={`/vessel/${boat.idplovila}`}>{boat["nazivplovila"]}</a>
                    </h1>
                    <div className="font-semibold text-lg text-gold mt-1 flex items-center gap-1">
                        {boat["model"]} - {boat["godinaproizvodnje"]} god.
                    </div>
                </div>
                <div className="mt-2">
                    <div className="text-lg text-gray-600 flex items-center gap-1">
                        Broj kabina: {boat["brojkabina"]} 
                    </div>
                    <div className="text-lg text-gray-600 flex items-center gap-1">
                        Broj ležajeva: {boat["brojlezajeva"]} 
                    </div>
                </div>
            </div>

            {/* treci stupac */}
            <div className="boat-card-footer">
                <div className="boat-card-header-inner">
                    <h1 className="text-navy font-title text-base">
                        {harborName ?? ""}
                    </h1>
                    <div className="text-2xl text-amber-500 font-bold my-1 gap-1">
                        {hasSelectedDays ? totalPrice : dailyPrice} {hasSelectedDays ? "€" : "€/dan"}
                    </div>
                </div>
                <button 
                    onClick={() => navigate(`/vessel/${boat.idplovila}`)}
                    className={`button fill-primary hover:cursor-pointer font-semibold rounded-md px-4 py-2 w-full ${!isHome ? 'md:w-auto' : ''} mt-2`}
                >
                    Rezerviraj
                </button>
            </div>
        </div>
    );
}

export default BoatCard;