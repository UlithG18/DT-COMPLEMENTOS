(function () {
  'use strict';

  const API_URL = window.location.origin.replace(/\/$/, '');
  const TOKEN_KEY = 'pqrs_token';
  const USER_KEY = 'pqrs_user';
  const TENANT_KEY = 'pqrs_tenant_id';
  const state = { tickets: [], articles: [], deflections: 0, selectedTicket: null };

  const statusNames = ['Open', 'In progress', 'Resolved', 'Escalated'];
  const priorityNames = ['Low', 'Medium', 'High', 'Critical'];
  const typeNames = ['Question', 'Complaint', 'Claim', 'Suggestion', 'Other'];
  const sentimentNames = ['Positive', 'Neutral', 'Negative'];

  function getSession() {
    try {
      const token = localStorage.getItem(TOKEN_KEY);
      const user = JSON.parse(localStorage.getItem(USER_KEY) || 'null');
      const tenantId = localStorage.getItem(TENANT_KEY);
      if (!token || !user || !tenantId) return null;
      return { token, user, tenantId };
    } catch (_) {
      return null;
    }
  }

  const session = getSession();
  if (!session) {
    window.location.replace('/auth/index.html');
    return;
  }

  const el = {
    views: document.querySelectorAll('.view'),
    navLinks: document.querySelectorAll('.nav-link'),
    pageTitle: document.getElementById('pageTitle'),
    greetingName: document.getElementById('greetingName'),
    sideUserName: document.getElementById('sideUserName'),
    sideUserRole: document.getElementById('sideUserRole'),
    sideAvatar: document.getElementById('sideAvatar'),
    topAvatar: document.getElementById('topAvatar'),
    navTicketCount: document.getElementById('navTicketCount'),
    flash: document.getElementById('flash'),
    metricTotal: document.getElementById('metricTotal'),
    metricOpen: document.getElementById('metricOpen'),
    metricHigh: document.getElementById('metricHigh'),
    metricDeflections: document.getElementById('metricDeflections'),
    distribution: document.getElementById('distribution'),
    recentTickets: document.getElementById('recentTickets'),
    ticketsTable: document.getElementById('ticketsTable'),
    ticketsEmpty: document.getElementById('ticketsEmpty'),
    ticketResultCount: document.getElementById('ticketResultCount'),
    ticketSearch: document.getElementById('ticketSearch'),
    ticketStatusFilter: document.getElementById('ticketStatusFilter'),
    ticketPriorityFilter: document.getElementById('ticketPriorityFilter'),
    ticketDetail: document.getElementById('ticketDetail'),
    detailTitle: document.getElementById('detailTitle'),
    detailDescription: document.getElementById('detailDescription'),
    detailAvatar: document.getElementById('detailAvatar'),
    detailCustomer: document.getElementById('detailCustomer'),
    detailEmail: document.getElementById('detailEmail'),
    detailType: document.getElementById('detailType'),
    detailPriority: document.getElementById('detailPriority'),
    detailSentiment: document.getElementById('detailSentiment'),
    detailRag: document.getElementById('detailRag'),
    detailSummary: document.getElementById('detailSummary'),
    detailStatus: document.getElementById('detailStatus'),
    articleList: document.getElementById('articleList'),
    articleCount: document.getElementById('articleCount'),
    articleSearch: document.getElementById('articleSearch'),
    articleForm: document.getElementById('articleForm'),
    articleTitle: document.getElementById('articleTitle'),
    articleCategory: document.getElementById('articleCategory'),
    articleContent: document.getElementById('articleContent'),
    articleFeedback: document.getElementById('articleFeedback'),
    ticketModal: document.getElementById('ticketModal'),
    ticketForm: document.getElementById('ticketForm'),
    ticketFeedback: document.getElementById('ticketFeedback'),
    newCustomerName: document.getElementById('newCustomerName'),
    newCustomerEmail: document.getElementById('newCustomerEmail'),
    newTicketTitle: document.getElementById('newTicketTitle'),
    newTicketDescription: document.getElementById('newTicketDescription'),
    createTicketButton: document.getElementById('createTicketButton'),
    sidebar: document.getElementById('sidebar')
  };

  function valueName(value, names) {
    return typeof value === 'number' ? (names[value] || 'Unknown') : (value || 'Unknown');
  }

  function escapeHtml(value) {
    return String(value ?? '').replace(/[&<>'"]/g, (character) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', "'": '&#39;', '"': '&quot;' }[character]));
  }

  function initials(name) {
    return String(name || 'A').split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase();
  }

  function formatDate(value) {
    if (!value) return '--';
    return new Intl.DateTimeFormat('en', { month: 'short', day: 'numeric', year: 'numeric' }).format(new Date(value));
  }

  async function parseError(response) {
    try {
      const data = await response.json();
      return data.message || data.title || 'The request could not be completed.';
    } catch (_) {
      return 'The request could not be completed.';
    }
  }

  async function apiRequest(path, options) {
    const response = await fetch(`${API_URL}${path}`, {
      ...options,
      headers: {
        Accept: 'application/json',
        'Content-Type': 'application/json',
        Authorization: `Bearer ${session.token}`,
        'X-Tenant-Id': session.tenantId,
        ...(options?.headers || {})
      }
    });

    if (response.status === 401) {
      localStorage.removeItem(TOKEN_KEY);
      localStorage.removeItem(USER_KEY);
      localStorage.removeItem(TENANT_KEY);
      window.location.replace('/auth/index.html');
      throw new Error('Your session expired.');
    }
    if (!response.ok) throw new Error(await parseError(response));
    return response.status === 204 ? null : response.json();
  }

  function showFlash(message) {
    el.flash.textContent = message;
    el.flash.classList.add('is-visible');
    window.clearTimeout(showFlash.timeout);
    showFlash.timeout = window.setTimeout(() => el.flash.classList.remove('is-visible'), 3500);
  }

  function collection(value) {
    return Array.isArray(value) ? value : [];
  }

  async function loadData() {
    el.connectionText.textContent = 'Refreshing workspace';
    const [ticketsResult, articlesResult, deflectionsResult] = await Promise.allSettled([
      apiRequest('/api/v1/tickets'),
      apiRequest('/api/v1/kb-articles'),
      apiRequest('/api/v1/widget/deflections')
    ]);

    if (ticketsResult.status === 'fulfilled') state.tickets = collection(ticketsResult.value);
    if (articlesResult.status === 'fulfilled') state.articles = collection(articlesResult.value);
    if (deflectionsResult.status === 'fulfilled') state.deflections = deflectionsResult.value?.deflectedTicketCount || 0;
    el.connectionText.textContent = 'Workspace connected';
    renderAll();
  }

  function renderAll() {
    renderMetrics();
    renderDistribution();
    renderRecentTickets();
    renderTickets();
    renderArticles();
  }

  function renderMetrics() {
    const open = state.tickets.filter((ticket) => Number(ticket.status) === 0 || ticket.status === 'Open').length;
    const high = state.tickets.filter((ticket) => Number(ticket.priority) >= 2 || ticket.priority === 'High' || ticket.priority === 'Critical').length;
    el.metricTotal.textContent = state.tickets.length;
    el.metricOpen.textContent = open;
    el.metricHigh.textContent = high;
    el.metricDeflections.textContent = state.deflections;
    el.navTicketCount.textContent = state.tickets.length;
  }

  function renderDistribution() {
    const counts = statusNames.map((_, index) => state.tickets.filter((ticket) => Number(ticket.status) === index).length);
    const max = Math.max(...counts, 1);
    const colors = ['', 'blue', 'purple', 'rose'];
    el.distribution.innerHTML = statusNames.map((name, index) => `<div class="distribution-row"><span>${name}</span><div class="distribution-bar"><div class="distribution-fill ${colors[index]}" style="width:${Math.max(counts[index] / max * 100, counts[index] ? 7 : 0)}%"></div></div><strong>${counts[index]}</strong></div>`).join('');
  }

  function renderRecentTickets() {
    const recent = [...state.tickets].sort((a, b) => new Date(b.createdAt) - new Date(a.createdAt)).slice(0, 4);
    if (!recent.length) {
      el.recentTickets.innerHTML = '<p class="empty-state">No tickets yet.</p>';
      return;
    }
    el.recentTickets.innerHTML = recent.map((ticket) => `<div class="activity-row"><span class="activity-dot"></span><div class="activity-copy"><strong>${escapeHtml(ticket.title)}</strong><span>${escapeHtml(ticket.customerName || 'Anonymous')} · ${formatDate(ticket.createdAt)}</span></div><span class="activity-priority">${escapeHtml(valueName(ticket.priority, priorityNames))}</span></div>`).join('');
  }

  function filteredTickets() {
    const query = el.ticketSearch.value.trim().toLowerCase();
    const status = el.ticketStatusFilter.value;
    const priority = el.ticketPriorityFilter.value;
    return state.tickets.filter((ticket) => {
      const text = `${ticket.title} ${ticket.description} ${ticket.customerName} ${ticket.customerEmail}`.toLowerCase();
      return (!query || text.includes(query)) && (status === '' || String(ticket.status) === status) && (priority === '' || String(ticket.priority) === priority);
    });
  }

  function renderTickets() {
    const tickets = filteredTickets();
    el.ticketResultCount.textContent = `${tickets.length} result${tickets.length === 1 ? '' : 's'}`;
    el.ticketsEmpty.hidden = tickets.length > 0;
    el.ticketsTable.innerHTML = tickets.map((ticket) => {
      const selected = state.selectedTicket?.id === ticket.id ? ' class="is-selected"' : '';
      const priority = valueName(ticket.priority, priorityNames);
      const status = valueName(ticket.status, statusNames);
      const priorityClass = priority.toLowerCase();
      const statusClass = status === 'Resolved' ? 'resolved' : status === 'In progress' ? 'progress' : '';
      return `<tr${selected} data-ticket-id="${ticket.id}"><td>${escapeHtml(ticket.title)}</td><td><div class="customer-cell"><strong>${escapeHtml(ticket.customerName || 'Unknown')}</strong><span>${escapeHtml(ticket.customerEmail || '')}</span></div></td><td><span class="pill ${priorityClass}">${escapeHtml(priority)}</span></td><td><span class="pill ${statusClass}">${escapeHtml(status)}</span></td><td>${formatDate(ticket.createdAt)}</td></tr>`;
    }).join('');
    el.ticketsTable.querySelectorAll('[data-ticket-id]').forEach((row) => row.addEventListener('click', () => selectTicket(row.dataset.ticketId)));
  }

  function selectTicket(id) {
    const ticket = state.tickets.find((item) => item.id === id);
    if (!ticket) return;
    state.selectedTicket = ticket;
    el.ticketDetail.hidden = false;
    el.detailTitle.textContent = ticket.title || 'Untitled ticket';
    el.detailDescription.textContent = ticket.description || 'No description provided.';
    el.detailAvatar.textContent = initials(ticket.customerName);
    el.detailCustomer.textContent = ticket.customerName || 'Unknown customer';
    el.detailEmail.textContent = ticket.customerEmail || 'No email provided';
    el.detailType.textContent = valueName(ticket.type, typeNames);
    el.detailPriority.textContent = valueName(ticket.priority, priorityNames);
    el.detailSentiment.textContent = valueName(ticket.sentiment, sentimentNames);
    el.detailRag.textContent = ticket.resolvedByRag ? 'Yes' : 'No';
    el.detailSummary.textContent = ticket.summary || 'No summary available.';
    el.detailStatus.value = String(typeof ticket.status === 'number' ? ticket.status : statusNames.indexOf(ticket.status));
    renderTickets();
  }

  function renderArticles() {
    const query = el.articleSearch.value.trim().toLowerCase();
    const articles = state.articles.filter((article) => `${article.title} ${article.content} ${article.category}`.toLowerCase().includes(query));
    el.articleCount.textContent = `${state.articles.length} article${state.articles.length === 1 ? '' : 's'}`;
    if (!articles.length) {
      el.articleList.innerHTML = '<p class="empty-state">No articles match your search.</p>';
      return;
    }
    el.articleList.innerHTML = articles.map((article, index) => `<article class="article-item"><span class="article-number">${String(index + 1).padStart(2, '0')}</span><div class="article-copy"><strong>${escapeHtml(article.title)}</strong><span>${escapeHtml(article.category)}</span><p>${escapeHtml(article.content)}</p></div><button class="article-delete" type="button" data-delete-article="${article.id}" aria-label="Delete article">x</button></article>`).join('');
    el.articleList.querySelectorAll('[data-delete-article]').forEach((button) => button.addEventListener('click', () => deleteArticle(button.dataset.deleteArticle)));
  }

  function showView(viewName) {
    el.views.forEach((view) => view.classList.toggle('is-active', view.id === `${viewName}View`));
    el.navLinks.forEach((link) => link.classList.toggle('is-active', link.dataset.view === viewName));
    el.pageTitle.textContent = viewName === 'knowledge' ? 'Knowledge base' : viewName[0].toUpperCase() + viewName.slice(1);
    el.sidebar.classList.remove('is-open');
  }

  function openTicketModal() { el.ticketModal.hidden = false; el.newCustomerName.focus(); }
  function closeTicketModal() { el.ticketModal.hidden = true; el.ticketForm.reset(); el.ticketFeedback.textContent = ''; }

  async function saveStatus() {
    if (!state.selectedTicket) return;
    try {
      const updated = await apiRequest(`/api/v1/tickets/${state.selectedTicket.id}/status`, { method: 'PUT', body: JSON.stringify({ status: Number(el.detailStatus.value) }) });
      state.tickets = state.tickets.map((ticket) => ticket.id === updated.id ? updated : ticket);
      state.selectedTicket = updated;
      renderAll();
      selectTicket(updated.id);
      showFlash('Ticket status updated.');
    } catch (error) { showFlash(error.message); }
  }

  async function rerunTriage() {
    if (!state.selectedTicket) return;
    try {
      const updated = await apiRequest(`/api/v1/tickets/${state.selectedTicket.id}/triage`, { method: 'POST', body: '{}' });
      state.tickets = state.tickets.map((ticket) => ticket.id === updated.id ? updated : ticket);
      state.selectedTicket = updated;
      renderAll();
      selectTicket(updated.id);
      showFlash('AI triage completed.');
    } catch (error) { showFlash(error.message); }
  }

  async function createTicket(event) {
    event.preventDefault();
    el.createTicketButton.disabled = true;
    try {
      await apiRequest('/api/v1/tickets', { method: 'POST', body: JSON.stringify({ title: el.newTicketTitle.value.trim(), description: el.newTicketDescription.value.trim(), customerName: el.newCustomerName.value.trim(), customerEmail: el.newCustomerEmail.value.trim(), resolvedByRag: false, submittedBy: session.user.email }) });
      closeTicketModal();
      await loadData();
      showFlash('Ticket created and triaged.');
    } catch (error) { el.ticketFeedback.textContent = error.message; } finally { el.createTicketButton.disabled = false; }
  }

  async function saveArticle(event) {
    event.preventDefault();
    const button = document.getElementById('saveArticle');
    button.disabled = true;
    el.articleFeedback.textContent = '';
    try {
      await apiRequest('/api/v1/kb-articles', { method: 'POST', body: JSON.stringify({ title: el.articleTitle.value.trim(), category: el.articleCategory.value.trim(), content: el.articleContent.value.trim() }) });
      el.articleForm.reset();
      await loadData();
      el.articleFeedback.textContent = 'Article saved and embedded for RAG.';
      el.articleFeedback.classList.add('is-success');
    } catch (error) { el.articleFeedback.textContent = error.message; el.articleFeedback.classList.remove('is-success'); } finally { button.disabled = false; }
  }

  async function deleteArticle(id) {
    if (!window.confirm('Delete this knowledge article?')) return;
    try { await apiRequest(`/api/v1/kb-articles/${id}`, { method: 'DELETE' }); await loadData(); showFlash('Article deleted.'); } catch (error) { showFlash(error.message); }
  }

  function signOut() {
    localStorage.removeItem(TOKEN_KEY); localStorage.removeItem(USER_KEY); localStorage.removeItem(TENANT_KEY); window.location.replace('/auth/index.html');
  }

  const displayName = session.user.fullName || session.user.email?.split('@')[0] || 'agent';
  el.greetingName.textContent = displayName.split(' ')[0];
  el.sideUserName.textContent = displayName;
  el.sideUserRole.textContent = session.user.role || 'Support agent';
  el.sideAvatar.textContent = initials(displayName);
  el.topAvatar.textContent = initials(displayName);

  el.navLinks.forEach((link) => link.addEventListener('click', () => showView(link.dataset.view)));
  document.querySelectorAll('[data-view-target]').forEach((button) => button.addEventListener('click', () => showView(button.dataset.viewTarget)));
  document.querySelectorAll('[data-open-create]').forEach((button) => button.addEventListener('click', openTicketModal));
  document.querySelectorAll('[data-open-article]').forEach((button) => button.addEventListener('click', () => { showView('knowledge'); el.articleTitle.focus(); }));
  document.querySelectorAll('[data-close-modal]').forEach((button) => button.addEventListener('click', closeTicketModal));
  document.getElementById('mobileMenu').addEventListener('click', () => el.sidebar.classList.toggle('is-open'));
  document.getElementById('sideLogout').addEventListener('click', signOut);
  document.getElementById('closeDetail').addEventListener('click', () => { el.ticketDetail.hidden = true; state.selectedTicket = null; renderTickets(); });
  document.getElementById('saveStatus').addEventListener('click', saveStatus);
  document.getElementById('rerunTriage').addEventListener('click', rerunTriage);
  document.getElementById('overviewRefresh').addEventListener('click', loadData);
  document.getElementById('ticketsRefresh').addEventListener('click', loadData);
  el.ticketSearch.addEventListener('input', renderTickets);
  el.ticketStatusFilter.addEventListener('change', renderTickets);
  el.ticketPriorityFilter.addEventListener('change', renderTickets);
  el.articleSearch.addEventListener('input', renderArticles);
  el.ticketForm.addEventListener('submit', createTicket);
  el.articleForm.addEventListener('submit', saveArticle);
  document.addEventListener('keydown', (event) => { if (event.key === 'Escape') closeTicketModal(); });

  loadData().catch((error) => showFlash(error.message));
})();
