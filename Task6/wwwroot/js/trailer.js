const trailer = document.getElementById("trailer");
const video = trailer.querySelector("video");
const trailerStatus = trailer.querySelector(".trailer-status");

movies.addEventListener("click", event => {
    const preview = event.target.closest(".preview");
    if (preview) playTrailer(preview);
});

function showStatus(text, loading) {
    trailerStatus.firstElementChild.hidden = !loading;
    trailerStatus.lastElementChild.textContent = text;
    trailerStatus.hidden = false;
}

function playTrailer(preview) {
    showStatus(labels.rendering, true);
    video.poster = preview.querySelector("img").src;
    trailer.showModal();
    video.src = preview.dataset.url;
    video.play().catch(error => {
        if (error.name === "NotAllowedError") trailerStatus.hidden = true;
        else if (error.name !== "AbortError") showStatus(labels.trailerError, false);
    });
}

video.onplaying = () => trailerStatus.hidden = true;
video.onended = () => trailer.close();
trailer.querySelector(".btn-close").onclick = () => trailer.close();
trailer.onclose = () => {
    video.removeAttribute("src");
    video.removeAttribute("poster");
    video.load();
};
