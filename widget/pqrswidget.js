(function () {
  'use strict';

  const host = document.currentScript;
  const TENANT_ID = host?.getAttribute('data-tenant') || host?.getAttribute('data-tenant-id') || '';
  const API_URL = (host?.getAttribute('data-api-url') || window.location.origin).replace(/\/$/, '');

  const CSS = `
    :host {
      all: initial;
      font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
      position: fixed;
      bottom: 24px;
      right: 24px;
      z-index: 999999;
    }
    * { box-sizing: border-box; margin: 0; padding: 0; }

    .pqrs-trigger {
      width: 60px;
      height: 60px;
      border-radius: 50%;
      background: linear-gradient(135deg, #6366f1, #8b5cf6);
      border: none;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      box-shadow: 0 4px 20px rgba(99, 102, 241, 0.4);
      transition: transform 0.2s, box-shadow 0.2s;
    }
    .pqrs-trigger:hover {
      transform: scale(1.08);
      box-shadow: 0 6px 28px rgba(99, 102, 241, 0.55);
    }
    .pqrs-trigger svg {
      width: 28px;
      height: 28px;
      fill: white;
    }

    .pqrs-panel {
      display: none;
      position: absolute;
      bottom: 72px;
      right: 0;
      width: 380px;
      height: 540px;
      background: #ffffff;
      border-radius: 16px;
      box-shadow: 0 12px 48px rgba(0,0,0,0.15);
      overflow: hidden;
      flex-direction: column;
      animation: pqrs-slide-up 0.3s ease;
    }
    .pqrs-panel.open { display: flex; }

    @keyframes pqrs-slide-up {
      from { opacity: 0; transform: translateY(16px); }
      to { opacity: 1; transform: translateY(0); }
    }

    .pqrs-header {
      background: linear-gradient(135deg, #6366f1, #8b5cf6);
      color: white;
      padding: 18px 20px;
      display: flex;
      align-items: center;
      gap: 10px;
    }
    .pqrs-header-icon {
      width: 32px;
      height: 32px;
      border-radius: 8px;
      background: rgba(255,255,255,0.2);
      display: flex;
      align-items: center;
      justify-content: center;
    }
    .pqrs-header-icon svg { width: 18px; height: 18px; fill: white; }
    .pqrs-header-text h3 { font-size: 15px; font-weight: 600; }
    .pqrs-header-text span { font-size: 11px; opacity: 0.85; }
    .pqrs-close {
      margin-left: auto;
      background: none;
      border: none;
      cursor: pointer;
      padding: 4px;
    }
    .pqrs-close svg { width: 18px; height: 18px; fill: white; }

    .pqrs-body {
      flex: 1;
      display: flex;
      flex-direction: column;
      overflow: hidden;
    }

    .pqrs-messages {
      flex: 1;
      overflow-y: auto;
      padding: 16px;
      display: flex;
      flex-direction: column;
      gap: 12px;
    }
    .pqrs-msg {
      max-width: 85%;
      padding: 10px 14px;
      border-radius: 14px;
      font-size: 13px;
      line-height: 1.5;
      word-break: break-word;
    }
    .pqrs-msg.user {
      align-self: flex-end;
      background: linear-gradient(135deg, #6366f1, #8b5cf6);
      color: white;
      border-bottom-right-radius: 4px;
    }
    .pqrs-msg.bot {
      align-self: flex-start;
      background: #f1f5f9;
      color: #334155;
      border-bottom-left-radius: 4px;
    }
    .pqrs-msg.system {
      align-self: center;
      background: #ecfdf5;
      color: #065f46;
      font-size: 12px;
      border-radius: 8px;
      text-align: center;
    }
    .pqrs-msg.error {
      align-self: center;
      background: #fef2f2;
      color: #991b1b;
      font-size: 12px;
      border-radius: 8px;
    }

    .pqrs-feedback {
      display: none;
      flex-direction: column;
      align-items: center;
      gap: 8px;
      margin: 0 16px 12px;
    }
    .pqrs-feedback.show { display: flex; }
    .pqrs-feedback p { font-size: 12px; color: #475569; font-weight: 600; }
    .pqrs-feedback-btns { display: flex; gap: 8px; width: 100%; }
    .pqrs-feedback-btns button {
      flex: 1;
      padding: 9px;
      border-radius: 10px;
      font-size: 13px;
      font-weight: 600;
      cursor: pointer;
      transition: opacity 0.2s;
      border: 1px solid #e2e8f0;
      background: white;
      color: #475569;
    }
    .pqrs-feedback-btns button.pqrs-yes:hover { background: #ecfdf5; border-color: #34d399; color: #065f46; }
    .pqrs-feedback-btns button.pqrs-no:hover { background: #fef2f2; border-color: #f87171; color: #991b1b; }
    .pqrs-feedback-btns button:disabled { opacity: 0.4; cursor: not-allowed; }

    .pqrs-input-area {
      padding: 12px 16px;
      border-top: 1px solid #e2e8f0;
      display: flex;
      gap: 8px;
      align-items: center;
    }
    .pqrs-input-area input {
      flex: 1;
      border: 1px solid #e2e8f0;
      border-radius: 10px;
      padding: 10px 14px;
      font-size: 13px;
      outline: none;
      transition: border-color 0.2s;
    }
    .pqrs-input-area input:focus {
      border-color: #8b5cf6;
    }
    .pqrs-send {
      width: 38px;
      height: 38px;
      border-radius: 10px;
      background: linear-gradient(135deg, #6366f1, #8b5cf6);
      border: none;
      cursor: pointer;
      display: flex;
      align-items: center;
      justify-content: center;
      transition: opacity 0.2s;
    }
    .pqrs-send:hover { opacity: 0.85; }
    .pqrs-send svg { width: 18px; height: 18px; fill: white; }
    .pqrs-send:disabled { opacity: 0.4; cursor: not-allowed; }

    .pqrs-ticket-form {
      display: none;
      flex-direction: column;
      padding: 20px;
      gap: 14px;
      flex: 1;
      overflow-y: auto;
    }
    .pqrs-ticket-form.active { display: flex; }

    .pqrs-form-group { display: flex; flex-direction: column; gap: 5px; }
    .pqrs-form-group label {
      font-size: 12px;
      font-weight: 600;
      color: #475569;
    }
    .pqrs-form-group input,
    .pqrs-form-group textarea {
      border: 1px solid #e2e8f0;
      border-radius: 10px;
      padding: 10px 14px;
      font-size: 13px;
      outline: none;
      font-family: inherit;
      resize: vertical;
      transition: border-color 0.2s;
    }
    .pqrs-form-group input:focus,
    .pqrs-form-group textarea:focus {
      border-color: #8b5cf6;
    }
    .pqrs-form-group textarea { min-height: 90px; }

    .pqrs-btn-submit {
      padding: 12px;
      border: none;
      border-radius: 10px;
      background: linear-gradient(135deg, #6366f1, #8b5cf6);
      color: white;
      font-size: 14px;
      font-weight: 600;
      cursor: pointer;
      transition: opacity 0.2s;
    }
    .pqrs-btn-submit:hover { opacity: 0.85; }
    .pqrs-btn-submit:disabled { opacity: 0.4; cursor: not-allowed; }

    .pqrs-btn-back {
      padding: 10px;
      border: 1px solid #e2e8f0;
      border-radius: 10px;
      background: white;
      color: #64748b;
      font-size: 13px;
      cursor: pointer;
      transition: background 0.2s;
    }
    .pqrs-btn-back:hover { background: #f8fafc; }

    .pqrs-create-ticket-btn {
      display: none;
      margin: 8px 16px 12px;
      padding: 10px;
      border: 2px dashed #c7d2fe;
      border-radius: 10px;
      background: #eef2ff;
      color: #6366f1;
      font-size: 12px;
      font-weight: 600;
      cursor: pointer;
      text-align: center;
      transition: background 0.2s, border-color 0.2s;
    }
    .pqrs-create-ticket-btn:hover {
      background: #e0e7ff;
      border-color: #818cf8;
    }
    .pqrs-create-ticket-btn.visible { display: block; }

    .pqrs-spinner {
      display: inline-block;
      width: 20px;
      height: 20px;
      border: 2.5px solid #e2e8f0;
      border-top-color: #8b5cf6;
      border-radius: 50%;
      animation: pqrs-spin 0.7s linear infinite;
      align-self: flex-start;
    }
    @keyframes pqrs-spin { to { transform: rotate(360deg); } }

    .pqrs-empty-state {
      flex: 1;
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      gap: 10px;
      color: #94a3b8;
    }
    .pqrs-empty-state svg { width: 48px; height: 48px; fill: #cbd5e1; }
    .pqrs-empty-state p { font-size: 13px; text-align: center; }
  `;

  class PqrsWidget extends HTMLElement {
    constructor() {
      super();
      this.attachShadow({ mode: 'open' });
      this._isOpen = false;
      this._phase = 'chat';
      this._lastMessage = '';
    }

    connectedCallback() {
      this.render();
      this.bindEvents();
    }

    render() {
      this.shadowRoot.innerHTML = `
        <style>${CSS}</style>
        <button class="pqrs-trigger" aria-label="Open support chat">
          <svg viewBox="0 0 24 24"><path d="M20 2H4c-1.1 0-2 .9-2 2v18l4-4h14c1.1 0 2-.9 2-2V4c0-1.1-.9-2-2-2zm0 14H6l-2 2V4h16v12z"/></svg>
        </button>
        <div class="pqrs-panel">
          <div class="pqrs-header">
            <div class="pqrs-header-icon">
              <svg viewBox="0 0 24 24"><path d="M20 2H4c-1.1 0-2 .9-2 2v18l4-4h14c1.1 0 2-.9 2-2V4c0-1.1-.9-2-2-2z"/></svg>
            </div>
            <div class="pqrs-header-text">
              <h3>Support Center</h3>
              <span>We typically reply in a few minutes</span>
            </div>
            <button class="pqrs-close" aria-label="Close">
              <svg viewBox="0 0 24 24"><path d="M19 6.41L17.59 5 12 10.59 6.41 5 5 6.41 10.59 12 5 17.59 6.41 19 12 13.41 17.59 19 19 17.59 13.41 12z"/></svg>
            </button>
          </div>
          <div class="pqrs-body">
            <div class="pqrs-messages" id="messages">
              <div class="pqrs-empty-state" id="emptyState">
                <svg viewBox="0 0 24 24"><path d="M20 2H4c-1.1 0-2 .9-2 2v18l4-4h14c1.1 0 2-.9 2-2V4c0-1.1-.9-2-2-2zm0 14H6l-2 2V4h16v12z"/></svg>
                <p>How can we help you today?</p>
              </div>
            </div>
            <div class="pqrs-feedback" id="feedback">
              <p>Did this answer your question?</p>
              <div class="pqrs-feedback-btns">
                <button class="pqrs-yes" id="feedbackYes">Yes</button>
                <button class="pqrs-no" id="feedbackNo">No</button>
              </div>
            </div>
            <button class="pqrs-create-ticket-btn" id="createTicketBtn">
              + Create a support ticket
            </button>
            <div class="pqrs-input-area" id="chatInput">
              <input type="text" id="msgInput" placeholder="Type your message..." />
              <button class="pqrs-send" id="sendBtn" aria-label="Send">
                <svg viewBox="0 0 24 24"><path d="M2.01 21L23 12 2.01 3 2 10l15 2-15 2z"/></svg>
              </button>
            </div>
            <div class="pqrs-ticket-form" id="ticketForm">
              <div class="pqrs-form-group">
                <label>Name</label>
                <input type="text" id="customerName" placeholder="Your full name" />
              </div>
              <div class="pqrs-form-group">
                <label>Email</label>
                <input type="email" id="customerEmail" placeholder="you@example.com" />
              </div>
              <div class="pqrs-form-group">
                <label>Subject</label>
                <input type="text" id="ticketTitle" placeholder="Brief summary of your issue" />
              </div>
              <div class="pqrs-form-group">
                <label>Description</label>
                <textarea id="ticketDesc" placeholder="Describe your issue in detail..."></textarea>
              </div>
              <button class="pqrs-btn-submit" id="submitTicket">Submit Ticket</button>
              <button class="pqrs-btn-back" id="backToChat">Back to Chat</button>
            </div>
          </div>
        </div>
      `;
    }

    bindEvents() {
      const sr = this.shadowRoot;
      sr.querySelector('.pqrs-trigger').addEventListener('click', () => this.toggle());
      sr.querySelector('.pqrs-close').addEventListener('click', () => this.toggle());
      sr.querySelector('#sendBtn').addEventListener('click', () => this.sendMessage());
      sr.querySelector('#msgInput').addEventListener('keydown', (e) => {
        if (e.key === 'Enter') this.sendMessage();
      });
      sr.querySelector('#feedbackYes').addEventListener('click', () => this.onFeedbackYes());
      sr.querySelector('#feedbackNo').addEventListener('click', () => this.onFeedbackNo());
      sr.querySelector('#createTicketBtn').addEventListener('click', () => this.showTicketForm());
      sr.querySelector('#submitTicket').addEventListener('click', () => this.submitTicket());
      sr.querySelector('#backToChat').addEventListener('click', () => this.showChatPhase());
    }

    toggle() {
      this._isOpen = !this._isOpen;
      this.shadowRoot.querySelector('.pqrs-panel').classList.toggle('open', this._isOpen);
    }

    showChatPhase() {
      this.hideFeedback();
      this._phase = 'chat';
      this.shadowRoot.querySelector('#chatInput').style.display = 'flex';
      this.shadowRoot.querySelector('#ticketForm').classList.remove('active');
      this.shadowRoot.querySelector('#msgInput').focus();
    }

    showTicketForm() {
      this._phase = 'ticket';
      this.shadowRoot.querySelector('#chatInput').style.display = 'none';
      this.shadowRoot.querySelector('#ticketForm').classList.add('active');
      if (this._lastMessage && !this.shadowRoot.querySelector('#ticketTitle').value) {
        this.shadowRoot.querySelector('#ticketTitle').value = this._lastMessage.slice(0, 120);
      }
    }

    hideFeedback() {
      this.shadowRoot.querySelector('#feedback').classList.remove('show');
      this.disableFeedback(false);
    }

    disableFeedback(disabled) {
      const yes = this.shadowRoot.querySelector('#feedbackYes');
      const no = this.shadowRoot.querySelector('#feedbackNo');
      yes.disabled = disabled;
      no.disabled = disabled;
    }

    addMessage(text, type) {
      const messages = this.shadowRoot.querySelector('#messages');
      const emptyState = messages.querySelector('#emptyState');
      if (emptyState) emptyState.remove();

      const el = document.createElement('div');
      el.className = `pqrs-msg ${type}`;
      el.textContent = text;
      messages.appendChild(el);
      messages.scrollTop = messages.scrollHeight;
    }

    addSpinner() {
      const messages = this.shadowRoot.querySelector('#messages');
      const spinner = document.createElement('div');
      spinner.className = 'pqrs-spinner';
      spinner.id = 'loadingSpinner';
      messages.appendChild(spinner);
      messages.scrollTop = messages.scrollHeight;
      return spinner;
    }

    removeSpinner() {
      const spinner = this.shadowRoot.querySelector('#loadingSpinner');
      if (spinner) spinner.remove();
    }

    requestHeaders() {
      const headers = { 'Content-Type': 'application/json' };
      if (TENANT_ID) headers['X-Tenant-Id'] = TENANT_ID;
      return headers;
    }

    async sendMessage() {
      const input = this.shadowRoot.querySelector('#msgInput');
      const text = input.value.trim();
      if (!text) return;

      this.addMessage(text, 'user');
      input.value = '';
      this._lastMessage = text;
      this.hideFeedback();
      this.shadowRoot.querySelector('#createTicketBtn').classList.remove('visible');

      const sendBtn = this.shadowRoot.querySelector('#sendBtn');
      sendBtn.disabled = true;
      this.addSpinner();

      try {
        const response = await fetch(`${API_URL}/api/v1/widget/rag-search`, {
          method: 'POST',
          headers: this.requestHeaders(),
          body: JSON.stringify({ message: text })
        });

        this.removeSpinner();

        if (!response.ok) {
          const err = await response.json().catch(() => ({ message: 'An error occurred.' }));
          this.addMessage(err.message || 'Failed to get a response.', 'error');
          return;
        }

        const data = await response.json();
        this.addMessage(data.reply, 'bot');

        if (data.hasContext) {
          this.shadowRoot.querySelector('#feedback').classList.add('show');
        } else {
          this.shadowRoot.querySelector('#createTicketBtn').classList.add('visible');
        }
      } catch (err) {
        this.removeSpinner();
        this.addMessage('Network error. Please try again.', 'error');
      } finally {
        sendBtn.disabled = false;
      }
    }

    async onFeedbackYes() {
      this.disableFeedback(true);
      const sendBtn = this.shadowRoot.querySelector('#sendBtn');
      sendBtn.disabled = true;
      this.addSpinner();

      try {
        const response = await fetch(`${API_URL}/api/v1/widget/deflections`, {
          method: 'POST',
          headers: this.requestHeaders(),
          body: JSON.stringify({ message: this._lastMessage })
        });

        this.removeSpinner();
        sendBtn.disabled = false;

        if (!response.ok) {
          this.hideFeedback();
          this.addMessage('Could not record your feedback. Please try again.', 'error');
          return;
        }

        this.hideFeedback();
        this.addMessage('Great! Your question was resolved.', 'system');
      } catch (err) {
        this.removeSpinner();
        sendBtn.disabled = false;
        this.hideFeedback();
        this.addMessage('Network error. Please try again.', 'error');
      }
    }

    onFeedbackNo() {
      this.hideFeedback();
      this.showTicketForm();
    }

    async submitTicket() {
      const name = this.shadowRoot.querySelector('#customerName').value.trim();
      const email = this.shadowRoot.querySelector('#customerEmail').value.trim();
      const title = this.shadowRoot.querySelector('#ticketTitle').value.trim();
      const desc = this.shadowRoot.querySelector('#ticketDesc').value.trim();
      if (!title || !desc) return;

      const submitBtn = this.shadowRoot.querySelector('#submitTicket');
      submitBtn.disabled = true;
      submitBtn.textContent = 'Submitting...';

      try {
        const response = await fetch(`${API_URL}/api/v1/widget/tickets`, {
          method: 'POST',
          headers: this.requestHeaders(),
          body: JSON.stringify({
            title,
            description: desc,
            customerName: name,
            customerEmail: email,
            submittedBy: 'widget-user'
          })
        });

        if (!response.ok) {
          const err = await response.json().catch(() => ({ message: 'Failed to create ticket.' }));
          this.addMessage(err.message || 'Failed to create ticket.', 'error');
          return;
        }

        const data = await response.json();
        this.showChatPhase();
        this.addMessage(`Ticket #${data.id.substring(0, 8)} created successfully. Our team will get back to you soon.`, 'system');
        this.shadowRoot.querySelector('#customerName').value = '';
        this.shadowRoot.querySelector('#customerEmail').value = '';
        this.shadowRoot.querySelector('#ticketTitle').value = '';
        this.shadowRoot.querySelector('#ticketDesc').value = '';
      } catch (err) {
        this.addMessage('Network error. Please try again.', 'error');
      } finally {
        submitBtn.disabled = false;
        submitBtn.textContent = 'Submit Ticket';
      }
    }
  }

  if (!customElements.get('pqrs-widget')) {
    customElements.define('pqrs-widget', PqrsWidget);
  }

  const widget = document.createElement('pqrs-widget');
  widget.setAttribute('data-tenant-id', TENANT_ID);
  widget.setAttribute('data-api-url', API_URL);
  document.body.appendChild(widget);
})();