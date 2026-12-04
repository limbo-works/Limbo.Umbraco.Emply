import { LitElement, html, css } from "@umbraco-cms/backoffice/external/lit";
import { UmbElementMixin } from "@umbraco-cms/backoffice/element-api";

export default class LimboEmplyLastUpdatedPropertyEditorElement extends UmbElementMixin(LitElement) {

    static properties = {
        value: { type: String }
    };

    #dateOptions = {
        day: "numeric",
        hour: "numeric",
        minute: "numeric",
        month: "long",
        second: "numeric",
        year: "numeric"
    };

    constructor() {
        super();
        this._value = undefined;
        this._date = null;
    }

    get value() {
        return this._value;
    }

    set value(value) {

        const oldValue = this._value;

        if (oldValue === value) return;

        this._value = value;

        if (typeof value === "string") {
            if (value.startsWith("_")) value = value.slice(1);
            this._date = new Date(value);
        } else {
            this._date = undefined;
        }

        this.requestUpdate("value", oldValue);

    }

    #formatFromNow(date) {
        if (!date) return "";
        const seconds = Math.floor((Date.now() - date.getTime()) / 1000);
        const rtf = new Intl.RelativeTimeFormat(this.localize.lang(), { numeric: "auto" });
        const abs = Math.abs(seconds);
        if (abs < 60) return rtf.format(-seconds, "second");
        if (abs < 3600) return rtf.format(-Math.round(seconds / 60), "minute");
        if (abs < 86400) return rtf.format(-Math.round(seconds / 3600), "hour");
        return rtf.format(-Math.round(seconds / 86400), "day");
    }

    render() {

        const date = this._date;

        if (!date || isNaN(date.getTime())) {
            return html`<div><em>N/A</em></div>`;
        }

        return html`
            <div class="container">
                <span class="date">${this.localize.date(date, this.#dateOptions)}</span>
                <span class="relative">(${this.#formatFromNow(date)})</span>
            </div>
        `;

    }

    static styles = css`
        .date {
            font-weight: 500;
            color: #1e293b;
        }
        .relative {
            color: #64748b;
            margin-left: 3px;
            font-size: smaller;
        }
    `;

}

customElements.define("limbo-emply-last-updated-property-editor", LimboEmplyLastUpdatedPropertyEditorElement);