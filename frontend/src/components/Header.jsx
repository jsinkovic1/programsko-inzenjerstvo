import {useEffect, useState} from "react";
import {FaUserCircle} from "react-icons/fa";

function Logo() {
    return (
        <svg className="size-12 fill-none" viewBox="0 0 88 88" role="img" aria-label="Charterly logo">
            <path
                d="M85.5 44C85.5 66.9198 66.9198 85.5 44 85.5C21.0802 85.5 2.5 66.9198 2.5 44C2.5 21.0802 21.0802 2.5 44 2.5C66.9198 2.5 85.5 21.0802 85.5 44Z"
                strokeWidth="5" stroke="#98D3DF"/>
            <path d="M47.5828 2.37915V63.6418H7.28435L47.5828 2.37915Z" fill="#98D3DF"/>
            <path d="M61.8574 27.3601V58.8836H83.8643L61.8574 27.3601Z" fill="#98D3DF"/>
            <path d="M61.8574 7.13745V58.8835H26.7652L61.8574 7.13745Z" fill="#EFEFEF"/>
            <path d="M11.3009 69.5895H55.9096V83.8643L11.3009 69.5895Z" fill="#EFEFEF"/>
            <path d="M76.7269 69.5895H55.9096V83.8643L76.7269 69.5895Z" fill="#EFEFEF"/>

        </svg>
    );
}

const Header = () => {
    const [userData, setUserData] = useState(null);

    useEffect(() => {
        fetch("/api/auth/me").then(res => res.ok ? res.json() : null).then(data => setUserData(data)).catch(() => setUserData(null));
    }, []);
    
    function roleSpecificDropdownContent(role)
    {
        switch (role) {
            case "ADMINISTRATOR":
                return (
                    <a href={"/admin"}>
                        Admin
                    </a>)
            case "VODITELJ":
                return (
                    <a href={"/manage"}>
                        Kompanija
                    </a>)
            case "KORISNIK":
                return (
                    <a href={"/reservations"}>
                        Moje rezervacije
                    </a>)
            default:
                return null
        }
    }

    const handleLogout = async () => {
        const response = await fetch("/api/auth/logout", {
            method: "POST",
            headers: {
                "Content-type": "application/json; charset=UTF-8"
            },
            credentials: "include"
        })
        if (response.ok) setUserData(null);
    }

    var dropdown_elements = (
        <a href="/login">
            Prijava
        </a>

    );


    if (userData) {
        dropdown_elements = (
            <>
                <a href={"/profile"}>
                    {userData["mail"]}
                </a>
                {roleSpecificDropdownContent(userData["uloga"])}
                <button onClick={handleLogout} className={"cursor-pointer"}>
                    Odjava
                </button>
            </>
        )
    }

    return (
        <header className="relative flex h-16 items-center justify-between bg-blue-900 px-2.5 shadow-md">
            <a href="/" className="flex" aria-label="Charterly - početna">
                <Logo/>
            </a>

            <h1 className="absolute left-1/2 -translate-x-1/2 font-title text-2xl font-medium text-white">
                Charterly
            </h1>

            <div
                className={"icon-button fill-primary dropdown h-10 z-9999 flex flex-row items-center justify-center aspect-square font-sans text-base bg-gray-100 hover:bg-gray-200 focus:bg-gray-400 rounded-full shadow-md p-2"}>
                <FaUserCircle></FaUserCircle>
                <div className={"dropdown-content right-0"}>
                    {dropdown_elements}
                </div>
            </div>
        </header>)
}

export default Header;
