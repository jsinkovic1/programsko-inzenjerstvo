import {Component} from "react";
import "./DropdownDiv.css"
import {FaMinus, FaPlus} from "react-icons/fa6";

class DropdownDiv extends Component {
    state = {
        collapsed: true,
    };

    handleClick = () => {
        if (this.props.onToggle) {
            this.props.onToggle();
        } else {
            this.setState({
                collapsed: !this.state.collapsed
            });
        }
    }

    isCollapsed() {
        if (this.props.isOpen !== undefined) {
            return !this.props.isOpen;
        }
        return this.state.collapsed;
    }

    render() {
        const collapsed = this.isCollapsed();
        return (
            <div className={collapsed ? "dropdown-div-collapsed flex flex-col" : "dropdown-div-expanded flex flex-col"}>
                <div onClick={this.handleClick} className={"dropdown-div-header"}>
                    {collapsed ? <FaPlus className={"mr-1"} /> : <FaMinus className={"mr-1"}/>}
                    {this.props.header}
                </div>
                <div className={"dropdown-div-content-wrapper"}>
                    {this.props.children}
                </div>
            </div>)
    }

}

export default DropdownDiv