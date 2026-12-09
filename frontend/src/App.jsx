import './App.css'
import {BrowserRouter, Route, Routes} from "react-router-dom";
import Home from "./views/Home.jsx";
import Details from "./views/Details.jsx";
import Map from "./views/Map.jsx"
import Vessel from "./views/Vessel.jsx"
import Gallery from "./views/Gallery.jsx";
import Login from "./views/Login.jsx";
import Privacy from './views/Privacy.jsx';
import Terms from './views/Terms.jsx';
import Profile from "./views/Profile.jsx";
import Admin from "./views/Admin.jsx";
import Reservations from "./views/Reservations.jsx";
import Manage from "./views/Manage.jsx";


function App() {
    return (
        <BrowserRouter>

            {/* Routes */}
            <Routes>
                <Route path="/" element={<Home />} />
                <Route path="/map" element={<Map />} />
                <Route path="/details" element={<Details />} />
                <Route path="/vessel/:id" element={<Vessel />} />
                <Route path="/dev/gallery" element={<Gallery />} />
                <Route path="/login" element={<Login />} />
                <Route path="/profile" element={<Profile />} />
                <Route path="/privacy" element={<Privacy />} />
                <Route path="/terms" element={<Terms/>} />
                <Route path="/admin" element={<Admin/>} />
                <Route path="/manage" element={<Manage/>} />
                <Route path="/reservations" element={<Reservations/>} />
            </Routes>
        </BrowserRouter>
    );
}

export default App;