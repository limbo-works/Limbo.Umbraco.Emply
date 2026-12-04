import { LitElement, html, css } from "@umbraco-cms/backoffice/external/lit";
import { UmbElementMixin } from "@umbraco-cms/backoffice/element-api";

function parseDateTime(value) {
    return value ? new Date(value) : null;
}

function toJson(data) {
    return JSON.stringify(data, (key, value) => key.startsWith("$") ? undefined : value, 2);
}

function getValue(data, key) {
    let value = data[key]?.localization.find(x => x.locale == "da-DK")?.value ?? advertisements[a][key]?.localization[0].value;
    return value ? value : null;
}

export default class LimboEmplyJobDataPropertyEditorElement extends UmbElementMixin(LitElement) {

    static properties = {
        value: { type: String },
        _expanded: { type: Boolean, state: true }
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
        this._data = null;
        this._expanded = false;
    }

    get value() {
        return this._value;
    }

    set value(value) {

        const oldValue = this._value;

        if (oldValue === value) return;

        this._value = value;
        this._data = this._parseValue(value);

        this.requestUpdate("value", oldValue);

    }

    _parseValue(value) {

        if (value == null || value === "") {
            return null;
        }

        if (typeof value === "object") {
            return value;
        }

        if (typeof value !== "string") {
            return null;
        }

        try {

            const json = value.startsWith("_") ? value.slice(1) : value;

            const data = JSON.parse(json);

            data.$title = getValue(data, "title");
            data.$adUrl = getValue(data, "adUrl");
            data.$createDate = parseDateTime(data.created);
            data.$updateDate = parseDateTime(data.edited ?? data.updated ?? data.created);
            data.$deadline = parseDateTime(data.deadlineUTC ?? data.deadlineUtc ?? data.deadline);
            data.$location = data.location?.address;
            data.$size = (value.length / 1024).toFixed(2);

            return data;

        } catch (error) {

            console.error("Failed to parse Emply press release data:", error);

            return null;

        }

    }

    async #copyText() {
        await navigator.clipboard.writeText("Text to copy");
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

    #renderValue(value) {

        if (!value) return html`<em class="muted">N/A</em>`;

        if (value instanceof Date) {
            return html`
                <span class="date">${this.localize.date(value, this.#dateOptions)}</span>
                <span class="relative">(${this.#formatFromNow(value)})</span>
            `;
        }

        return value;

    }

    render() {

        const data = this._data;

        if (!data) {
            return html`<div><em>No job data associated with this node.</em></div>`;
        }

        return html`
            <uui-box>
                <div class="header">
                    <h4>${data.$title || "Unnamed Press Release"}</h4>
                </div>
                <table class="table details">
                    <tr>
                        <th>Oprettet</th>
                        <td>${this.#renderValue(data.$createDate)}</td>
                    </tr>
                    <tr>
                        <th>Opdateret</th>
                        <td>${this.#renderValue(data.$updateDate)}</td>
                    </tr>
                    <tr>
                        <th>Deadline</th>
                        <td>${this.#renderValue(data.$deadline)}</td>
                    </tr>
                    <tr>
                        <th>Lokation</th>
                        <td>${this.#renderValue(data.$location)}</td>
                    </tr>
                </table>
                <div class="actions">
                    <uui-button look="outline" @click=${() => this._expanded = !this._expanded}>
                        ${this._expanded ? "Hide raw JSON" : "Show raw JSON"}
                        <small class="muted">(${this._data.$size} KB)</small>
                    </uui-button>
                    <uui-button look="outline" label="Copy JSON" @click=${this.#copyText}>
                        Copy JSON
                    </uui-button>
                </div>
                ${this._expanded ? html`<pre class="json">${toJson(data)}</pre>` : ""}
            </uui-box>

        `;

    }

    static styles = css`

        uui-box {
            --uui-box-default-padding: 20px;
        }

        .header {
            margin-bottom: 12px;
        }

        h4 {
            margin: 0;
            font-size: 1.1rem;
            _color: #1e293b;
        }

        table.details th {
            text-align: left;
            padding-right: 15px;
            vertical-align: top;
        }

        .relative {
            color: #64748b;
            margin-left: 3px;
            font-size: smaller;
        }

        pre {
            margin: 0;
        }

        .actions {
            margin-top: 12px;
        }

        .json {
            margin: 12px 0 0 0;
            background: #f8fafc;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            padding: 12px;
            max-height: 250px;
            overflow-y: auto;
            font-size: 0.85rem;
            font-family: monospace;
        }

        .muted {
            color: #666;
        }

    `;

}

customElements.define("limbo-emply-job-data-property-editor", LimboEmplyJobDataPropertyEditorElement);