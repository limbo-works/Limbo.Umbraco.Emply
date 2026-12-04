import { LitElement, html, css } from "@umbraco-cms/backoffice/external/lit";
import { UmbElementMixin } from "@umbraco-cms/backoffice/element-api";

export default class LimboEmplyJobIdPropertyEditorElement extends UmbElementMixin(LitElement) {

    static properties = {
        value: { type: Number }
    };

    render() {

        if (!this.value) return html`<em>N/A</em>`;

        return html`
            <div class="label">
                <div class="prepend">
                    <umb-icon name="icon-key"></umb-icon>
                </div>
                <div class="value">
                    ${String(this.value ?? "")}
                </div>
            </div>
        `;
    }

    static styles = css`

        :host {
            display: flex;
        }

        .label {
            display: flex;
            align-items: center;
            border: 1px solid var(--uui-color-border);
            border-radius: var(--uui-border-radius);
        }

        .value {
            margin: 0 10px;
            font-family: monospace;
            user-select: all;
        }

        .prepend {
            display: flex;
            align-items: center;
            justify-content: center;
            align-self: stretch;
            height: 31px;
            min-width: 36px;
            margin-left: 0;
            box-sizing: border-box;
            background: var(--uui-color-surface-alt);
            border-right: 1px solid var(--uui-color-border);
            color: var(--uui-color-text-alt);
            user-select: none;
        }

        em {
            color: #666;
            font-style: italic;
        }

    `;

}

customElements.define("limbo-emply-job-id-property-editor", LimboEmplyJobIdPropertyEditorElement);