const toolbar = document.querySelector(".toolbar");
const seed = document.getElementById("seed");
const randomSeed = document.getElementById("randomSeed");
const movies = document.getElementById("movies");
const message = document.getElementById("message");
const prevPage = document.getElementById("prevPage");
const nextPage = document.getElementById("nextPage");
const pageNumber = document.getElementById("pageNumber");
const pageLabel = document.getElementById("pageLabel");
const galleryView = document.getElementById("galleryView");
const galleryEnd = document.getElementById("galleryEnd");

const locale = document.getElementById("locale");
let labels = JSON.parse(locale.selectedOptions[0].dataset.labels);
let currentPage = 1;
let timer;
let request;

const observer = new IntersectionObserver(([entry]) => {
    if (entry.isIntersecting && galleryView.checked) loadMovies(currentPage + 1);
}, { rootMargin: "160px" });

for (const group of document.querySelectorAll(".average")) {
    const [slider, field] = group.querySelectorAll("input");
    slider.oninput = () => field.value = slider.value;
    field.oninput = () => {
        if (field.validity.valid) slider.value = field.value;
    };
}

function setBusy(busy) {
    prevPage.disabled = busy || currentPage === 1;
    nextPage.disabled = busy;
    galleryEnd.textContent = busy && galleryView.checked ? labels.loading : "";
    if (busy) observer.disconnect();
}

function changeLanguage() {
    labels = JSON.parse(locale.selectedOptions[0].dataset.labels);
    document.documentElement.lang = locale.value;
    document.title = labels.catalog;
    for (const element of document.querySelectorAll("[data-text]"))
        element.textContent = labels[element.dataset.text];
    for (const element of document.querySelectorAll("[data-hint]")) {
        element.setAttribute("aria-label", labels[element.dataset.hint]);
        if (element.title) element.title = labels[element.dataset.hint];
    }
}

function settingsChanged() {
    clearTimeout(timer);
    request?.abort();
    setBusy(true);
    const invalid = toolbar.querySelector(":invalid");
    message.textContent = invalid?.validationMessage ?? "";
    galleryEnd.textContent = "";
    if (!invalid) timer = setTimeout(() => loadMovies(1), 250);
}

async function getResponse(url, signal) {
    const response = await fetch(url, { signal });
    if (!response.ok) throw new Error("HTTP " + response.status);
    return response;
}

function showMovies(page, rows) {
    if (!galleryView.checked || page === 1) {
        movies.replaceChildren(movies.tHead);
        window.scrollTo(0, 0);
    }
    movies.insertAdjacentHTML("beforeend", rows);
    currentPage = page;
    pageNumber.textContent = page;
    setBusy(false);
    if (galleryView.checked) observer.observe(galleryEnd);
}

function showError(page) {
    setBusy(false);
    const retry = document.createElement("button");
    retry.className = "btn btn-sm btn-outline-secondary";
    retry.textContent = labels.retry;
    retry.onclick = () => loadMovies(page);
    const target = galleryView.checked && page > 1 ? galleryEnd : message;
    target.replaceChildren(labels.loadError + " ", retry);
}

async function loadMovies(page) {
    const query = new URLSearchParams(new FormData(toolbar));
    query.set("page", page);
    request = new AbortController();
    message.textContent = "";
    setBusy(true);
    try {
        const response = await getResponse("/?handler=Movies&" + query, request.signal);
        showMovies(page, await response.text());
    } catch (error) {
        if (error.name !== "AbortError") showError(page);
    }
}

async function changeSeed() {
    const previous = seed.value;
    randomSeed.disabled = true;
    try {
        const response = await getResponse("/api/movies/seed");
        const data = await response.json();
        if (seed.value === previous) {
            seed.value = data.seed;
            settingsChanged();
        }
    } catch {
        message.textContent = labels.seedError;
    }
    randomSeed.disabled = false;
}

function changeView() {
    movies.classList.toggle("gallery", galleryView.checked);
    pageLabel.hidden = galleryView.checked;
    galleryEnd.hidden = !galleryView.checked;
    settingsChanged();
}

movies.addEventListener("click", event => {
    const row = event.target.closest(".movie");
    if (!row) return;
    const expanded = row.parentElement.classList.toggle("expanded");
    row.querySelector("button").setAttribute("aria-expanded", expanded);
});

toolbar.onsubmit = event => event.preventDefault();
locale.oninput = changeLanguage;
toolbar.oninput = settingsChanged;
document.querySelector(".view-switch").onchange = changeView;
prevPage.onclick = () => loadMovies(currentPage - 1);
nextPage.onclick = () => loadMovies(currentPage + 1);
randomSeed.onclick = changeSeed;
if (galleryView.checked) changeView();
