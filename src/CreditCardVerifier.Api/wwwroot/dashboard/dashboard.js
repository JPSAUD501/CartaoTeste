const batchLibrary = [
  { cardNumber: "4111111111111111", cardholderName: "Maria de Souza", birthDate: "1990-05-20", expected: "valid" },
  { cardNumber: "4111111111111", cardholderName: "Maria de Souza", birthDate: "1990-05-20", expected: "invalid" },
  { cardNumber: "4012888888881881", cardholderName: "Marina Prado", birthDate: "1988-11-02", expected: "valid" },
  { cardNumber: "378282246310005", cardholderName: "Bianca Melo", birthDate: "1985-07-15", expected: "valid" },
  { cardNumber: "6011111111111117", cardholderName: "Carlos Dias", birthDate: "1992-09-03", expected: "valid" },
  { cardNumber: "5105105105105100", cardholderName: "Rafael Campos", birthDate: "1991-04-18", expected: "valid" },
  { cardNumber: "5105105105105106", cardholderName: "Livia Moura", birthDate: "1994-12-28", expected: "invalid" },
  { cardNumber: "9111111111111111", cardholderName: "Ana Matos", birthDate: "1987-01-12", expected: "invalid" },
  { cardNumber: "4111A11111111111", cardholderName: "Joao Teste", birthDate: "1990-08-10", expected: "invalid" }
];

const state = {
  activeTraceId: null,
  summary: null,
  cards: [],
  events: [],
  timelineEvents: [],
  connection: null,
  batchRunning: false,
  batchStats: { total: 0, success: 0, failure: 0, completed: 0 }
};

const form = document.getElementById("card-form");
const submitButton = document.getElementById("submit-button");
const batchButton = document.getElementById("batch-button");
const batchButtonHeavy = document.getElementById("batch-button-heavy");
const hubStatus = document.getElementById("hub-status");
const activeTrace = document.getElementById("active-trace");
const cardsList = document.getElementById("cards-list");
const eventsList = document.getElementById("events-list");
const timelineEmpty = document.getElementById("timeline-empty");
const batchLog = document.getElementById("batch-log");
const batchBar = document.getElementById("batch-bar");

const metrics = {
  cards: document.getElementById("metric-cards"),
  success: document.getElementById("metric-success"),
  rejected: document.getElementById("metric-rejected"),
  consumed: document.getElementById("metric-consumed")
};

const batchMetrics = {
  total: document.getElementById("batch-total"),
  success: document.getElementById("batch-success"),
  failure: document.getElementById("batch-failure"),
  progress: document.getElementById("batch-progress")
};

const responseFields = {
  status: document.getElementById("response-status"),
  latency: document.getElementById("response-latency"),
  brand: document.getElementById("response-brand"),
  card: document.getElementById("response-card"),
  message: document.getElementById("response-message"),
  trace: document.getElementById("response-trace")
};

initialize().catch((error) => {
  console.error(error);
  setHubStatus("Falha ao carregar", "pill-error");
});

async function initialize() {
  bindPresets();
  bindForm();
  bindBatchButtons();
  resetBatchView();
  await loadInitialData();
  await connectHub();
}

function bindPresets() {
  document.querySelectorAll(".preset").forEach((button) => {
    button.addEventListener("click", () => {
      document.getElementById("card-number").value = button.dataset.cardNumber ?? "";
      document.getElementById("cardholder-name").value = button.dataset.cardholderName ?? "";
      document.getElementById("birth-date").value = button.dataset.birthDate ?? "";
      document.getElementById("card-number").focus();
    });
  });
}

function bindForm() {
  form.addEventListener("submit", async (event) => {
    event.preventDefault();

    const payload = {
      cardNumber: document.getElementById("card-number").value.trim(),
      cardholderName: document.getElementById("cardholder-name").value.trim(),
      birthDate: document.getElementById("birth-date").value
    };

    await runSingleValidation(payload);
  });
}

function bindBatchButtons() {
  batchButton.addEventListener("click", () => {
    void runBatch(batchLibrary);
  });

  batchButtonHeavy.addEventListener("click", () => {
    const heavyBatch = [...batchLibrary, ...batchLibrary, ...batchLibrary].map((item, index) => ({
      ...item,
      cardholderName: `${item.cardholderName} ${index + 1}`
    }));

    void runBatch(heavyBatch);
  });
}

async function runSingleValidation(payload) {
  const result = await submitCard(payload, { updateFocusTrace: true, announcePending: true });
  if (result) {
    await refreshData();
    renderTimeline();
  }
}

async function runBatch(entries) {
  if (state.batchRunning) {
    return;
  }

  state.batchRunning = true;
  batchButton.disabled = true;
  batchButtonHeavy.disabled = true;
  state.batchStats = { total: entries.length, success: 0, failure: 0, completed: 0 };
  batchLog.innerHTML = "";
  renderBatchStats();

  for (let index = 0; index < entries.length; index++) {
    const entry = entries[index];
    const result = await submitCard(entry, { updateFocusTrace: index === entries.length - 1, announcePending: false });
    state.batchStats.completed += 1;

    if (result && result.ok) {
      state.batchStats.success += 1;
    } else {
      state.batchStats.failure += 1;
    }

    appendBatchLogEntry(entry, result, index + 1, entries.length);
    renderBatchStats();
    await delay(220);
  }

  await refreshData();
  state.batchRunning = false;
  batchButton.disabled = false;
  batchButtonHeavy.disabled = false;
  batchMetrics.progress.textContent = "Concluido";
}

async function submitCard(payload, options) {
  const { updateFocusTrace, announcePending } = options;

  submitButton.disabled = true;
  if (announcePending) {
    responseFields.status.textContent = "Enviando";
    responseFields.message.textContent = "Processando a solicitacao e aguardando o trace da API.";
    responseFields.brand.textContent = "--";
    responseFields.card.textContent = "--";
    responseFields.trace.textContent = "--";
  }

  const startedAt = performance.now();

  try {
    const response = await fetch("/api/cards", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(payload)
    });

    const duration = Math.round(performance.now() - startedAt);
    const responseBody = await readJsonSafely(response);
    const traceId = response.headers.get("X-Trace-Id");

    if (updateFocusTrace && traceId) {
      state.activeTraceId = traceId;
      activeTrace.textContent = traceId;
    }

    updateResponsePanel(response, responseBody, traceId, duration);

    return {
      ok: response.ok,
      status: response.status,
      traceId,
      duration,
      body: responseBody
    };
  } catch (error) {
    console.error(error);
    responseFields.status.textContent = "Falha";
    responseFields.message.textContent = "Nao foi possivel falar com a API neste momento.";

    return {
      ok: false,
      status: 0,
      traceId: null,
      duration: Math.round(performance.now() - startedAt),
      body: { detail: "Falha de rede." }
    };
  } finally {
    submitButton.disabled = false;
  }
}

function updateResponsePanel(response, responseBody, traceId, duration) {
  responseFields.status.textContent = response.status ? String(response.status) : "Falha";
  responseFields.latency.textContent = `${duration} ms`;
  responseFields.trace.textContent = traceId ?? "--";

  if (response.ok) {
    responseFields.brand.textContent = responseBody.brand ?? "--";
    responseFields.card.textContent = responseBody.maskedCardNumber ?? "--";
    responseFields.message.textContent = "Cartao validado, persistido e encaminhado para a esteira de eventos.";
    return;
  }

  responseFields.brand.textContent = "--";
  responseFields.card.textContent = "--";
  responseFields.message.textContent = responseBody?.detail ?? "A API recusou a operacao.";
}

function appendBatchLogEntry(entry, result, current, total) {
  const item = document.createElement("article");
  item.className = "batch-log-item";

  const expectedLabel = entry.expected === "valid" ? "esperado: valido" : "esperado: invalido";
  const outcomeLabel = result?.ok ? "aceito" : "recusado";
  const toneClass = result?.ok ? "pill-success" : "pill-error";

  item.innerHTML = `
    <div class="stack-meta">
      <span class="pill ${toneClass}">${escapeHtml(outcomeLabel)}</span>
      <span>${current}/${total}</span>
      <span>${escapeHtml(expectedLabel)}</span>
      <span>${result?.duration ?? "--"} ms</span>
    </div>
    <strong>${escapeHtml(maskCard(entry.cardNumber))}</strong>
    <div class="stack-meta">
      <span>${escapeHtml(entry.cardholderName)}</span>
      <span>${result?.traceId ? `trace ${escapeHtml(shortTrace(result.traceId))}` : "sem trace"}</span>
      <span>${result?.status ? `HTTP ${result.status}` : "falha de rede"}</span>
    </div>
  `;

  batchLog.prepend(item);
}

function resetBatchView() {
  batchMetrics.total.textContent = "0";
  batchMetrics.success.textContent = "0";
  batchMetrics.failure.textContent = "0";
  batchMetrics.progress.textContent = "Parado";
  batchBar.style.width = "0%";
  batchLog.innerHTML = `<p class="empty-note">Nenhuma bateria em execucao. Use os botoes acima para disparar uma fila mista de cartoes.</p>`;
}

function renderBatchStats() {
  const { total, success, failure, completed } = state.batchStats;
  batchMetrics.total.textContent = String(total);
  batchMetrics.success.textContent = String(success);
  batchMetrics.failure.textContent = String(failure);

  if (!state.batchRunning && completed === 0) {
    batchMetrics.progress.textContent = "Parado";
    batchBar.style.width = "0%";
    return;
  }

  const percentage = total > 0 ? Math.round((completed / total) * 100) : 0;
  batchMetrics.progress.textContent = `${completed}/${total}`;
  batchBar.style.width = `${percentage}%`;
}

async function loadInitialData() {
  await refreshData();

  if (!state.activeTraceId && state.events.length > 0) {
    state.activeTraceId = state.events[0].traceId;
    activeTrace.textContent = state.activeTraceId;
  }

  renderAll();
}

async function refreshData() {
  const [summary, cards, events] = await Promise.all([
    fetchJson("/api/dashboard/summary"),
    fetchJson("/api/dashboard/cards?take=8"),
    fetchJson("/api/dashboard/events?take=24")
  ]);

  state.summary = summary;
  state.cards = cards;
  state.events = events;
  state.timelineEvents = pickTimelineEvents(events, state.activeTraceId);
  renderAll();
}

async function connectHub() {
  if (!window.signalR) {
    setHubStatus("SignalR indisponivel", "pill-error");
    return;
  }

  const connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/monitoring")
    .withAutomaticReconnect()
    .build();

  connection.on("monitoring-event", (monitoringEvent) => {
    state.events = [monitoringEvent, ...state.events].slice(0, 30);

    if (!state.activeTraceId) {
      state.activeTraceId = monitoringEvent.traceId;
      activeTrace.textContent = state.activeTraceId;
    }

    if (monitoringEvent.traceId === state.activeTraceId) {
      state.timelineEvents = pickTimelineEvents(state.events, state.activeTraceId);
      renderTimeline();
    }

    renderEvents();
  });

  connection.on("summary-updated", (summary) => {
    state.summary = summary;
    renderSummary();
    void refreshCards();
  });

  connection.onreconnecting(() => setHubStatus("Reconectando", "pill-warning"));
  connection.onreconnected(() => setHubStatus("Ao vivo", "pill-live"));
  connection.onclose(() => setHubStatus("Desconectado", "pill-error"));

  try {
    await connection.start();
    state.connection = connection;
    setHubStatus("Ao vivo", "pill-live");
  } catch (error) {
    console.error(error);
    setHubStatus("Falha no hub", "pill-error");
  }
}

async function refreshCards() {
  state.cards = await fetchJson("/api/dashboard/cards?take=8");
  renderCards();
}

function renderAll() {
  renderSummary();
  renderCards();
  renderEvents();
  renderTimeline();
  renderBatchStats();
}

function renderSummary() {
  if (!state.summary) {
    return;
  }

  metrics.cards.textContent = String(state.summary.registeredCards);
  metrics.success.textContent = String(state.summary.successfulRegistrations);
  metrics.rejected.textContent = String(state.summary.rejectedRequests);
  metrics.consumed.textContent = String(state.summary.consumedEvents);
}

function renderCards() {
  if (!state.cards || state.cards.length === 0) {
    cardsList.innerHTML = `<p class="empty-note">Nenhum cartao persistido ainda. Rode uma chamada valida para ver a lista se mover.</p>`;
    return;
  }

  cardsList.innerHTML = state.cards.map((card) => `
    <article class="stack-item">
      <strong>${escapeHtml(card.maskedCardNumber)}</strong>
      <div class="stack-meta">
        <span class="pill pill-success">${escapeHtml(card.brand)}</span>
        <span>${escapeHtml(card.cardholderName)}</span>
        <span>${formatDateTime(card.createdAtUtc)}</span>
      </div>
    </article>
  `).join("");
}

function renderEvents() {
  if (!state.events || state.events.length === 0) {
    eventsList.innerHTML = `<p class="empty-note">Nenhum evento operacional registrado ainda.</p>`;
    return;
  }

  eventsList.innerHTML = state.events.slice(0, 14).map((monitoringEvent) => `
    <article class="stack-item">
      <div class="stack-meta">
        <span class="pill ${severityClass(monitoringEvent.severity)}">${labelForStage(monitoringEvent.stage)}</span>
        <span>${escapeHtml(monitoringEvent.source)}</span>
        <span>${formatDateTime(monitoringEvent.occurredAtUtc)}</span>
      </div>
      <strong>${escapeHtml(monitoringEvent.message)}</strong>
      <div class="stack-meta">
        <span>Trace ${escapeHtml(shortTrace(monitoringEvent.traceId))}</span>
        ${monitoringEvent.maskedCardNumber ? `<span>${escapeHtml(monitoringEvent.maskedCardNumber)}</span>` : ""}
        ${monitoringEvent.brand ? `<span>${escapeHtml(monitoringEvent.brand)}</span>` : ""}
      </div>
    </article>
  `).join("");
}

function renderTimeline() {
  const items = Array.from(document.querySelectorAll(".timeline li"));
  items.forEach((item) => {
    item.classList.remove("is-active", "is-complete", "is-failed");
  });

  if (!state.activeTraceId || state.timelineEvents.length === 0) {
    timelineEmpty.hidden = false;
    return;
  }

  timelineEmpty.hidden = true;
  activeTrace.textContent = state.activeTraceId;
  const stages = state.timelineEvents.map((eventItem) => eventItem.stage);
  const latestStage = state.timelineEvents[0]?.stage;

  items.forEach((item) => {
    const stage = item.dataset.stage;
    if (!stage) {
      return;
    }

    if (stages.includes(stage)) {
      item.classList.add(isFailureStage(stage) ? "is-failed" : "is-complete");
    }

    if (stage === latestStage) {
      item.classList.add(isFailureStage(stage) ? "is-failed" : "is-active");
    }
  });
}

function setHubStatus(text, pillClass) {
  hubStatus.textContent = text;
  hubStatus.className = `pill ${pillClass}`;
}

function pickTimelineEvents(events, traceId) {
  if (!traceId) {
    return [];
  }

  return events
    .filter((monitoringEvent) => monitoringEvent.traceId === traceId)
    .sort((left, right) => right.id - left.id);
}

function severityClass(severity) {
  switch (severity) {
    case "info":
      return "pill-live";
    case "warning":
      return "pill-warning";
    case "error":
      return "pill-error";
    default:
      return "pill-neutral";
  }
}

function labelForStage(stage) {
  switch (stage) {
    case "request-received":
      return "Request recebida";
    case "payload-rejected":
      return "Payload invalido";
    case "business-rejected":
      return "Cartao recusado";
    case "card-persisted":
      return "Persistido";
    case "event-published":
      return "Evento publicado";
    case "event-consumed":
      return "Evento consumido";
    default:
      return stage;
  }
}

function isFailureStage(stage) {
  return stage === "payload-rejected" || stage === "business-rejected";
}

async function fetchJson(url) {
  const response = await fetch(url);
  if (!response.ok) {
    throw new Error(`Falha ao carregar ${url}`);
  }

  return response.json();
}

async function readJsonSafely(response) {
  const text = await response.text();
  if (!text) {
    return {};
  }

  try {
    return JSON.parse(text);
  } catch {
    return {};
  }
}

function formatDateTime(value) {
  return new Intl.DateTimeFormat("pt-BR", {
    dateStyle: "short",
    timeStyle: "medium",
    timeZone: "UTC"
  }).format(new Date(value));
}

function shortTrace(traceId) {
  return traceId.length > 12 ? `${traceId.slice(0, 12)}...` : traceId;
}

function maskCard(cardNumber) {
  const normalized = String(cardNumber).replaceAll(/\D/g, "");
  if (normalized.length < 10) {
    return normalized || "cartao sem formato";
  }

  return `${normalized.slice(0, 6)}${"*".repeat(Math.max(0, normalized.length - 10))}${normalized.slice(-4)}`;
}

function delay(ms) {
  return new Promise((resolve) => window.setTimeout(resolve, ms));
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll("\"", "&quot;")
    .replaceAll("'", "&#39;");
}
