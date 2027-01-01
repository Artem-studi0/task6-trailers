const trailer = document.getElementById("trailer");
const visual = trailer.querySelector(".trailer-visual");
const videos = [...trailer.querySelectorAll("video")];
const caption = trailer.querySelector(".trailer-caption");
const title = trailer.querySelector(".trailer-title");
const controls = trailer.querySelector(".trailer-controls");
const playButton = trailer.querySelector(".trailer-play");
const muteButton = trailer.querySelector(".trailer-mute");
const progress = trailer.querySelector(".trailer-progress");
const timeLabel = trailer.querySelector(".trailer-time");
const trailerStatus = trailer.querySelector(".trailer-status");
let player;

const grades = {
    cold: "saturate(.8) contrast(1.04) hue-rotate(2deg)",
    amber: "saturate(1.02) contrast(1.03) sepia(.08)",
    bright: "saturate(1.12) contrast(1.02)",
    film: "saturate(.9) contrast(1.04) brightness(.99)"
};

movies.addEventListener("click", event => {
    const preview = event.target.closest(".preview");
    if (preview) playTrailer(preview);
});

function showStatus(text, loading) {
    trailerStatus.firstElementChild.hidden = !loading;
    trailerStatus.lastElementChild.textContent = text;
    trailerStatus.hidden = false;
}

function clock(p) {
    return p.running ? Math.min(p.movie.trailer.duration, p.context.currentTime - p.startedAt) : p.position;
}

function updateControls(p) {
    const time = clock(p);
    progress.value = time;
    timeLabel.textContent = Math.floor(time / 60) + ":" + String(Math.floor(time % 60)).padStart(2, "0");
    playButton.firstElementChild.className = "bi " + (p.running ? "bi-pause-fill" : "bi-play-fill");
    const label = p.running ? "pauseTrailer" : "resumeTrailer";
    playButton.dataset.hint = label;
    playButton.setAttribute("aria-label", labels[label]);
    playButton.disabled = p.loading;
    muteButton.firstElementChild.className = "bi " + (p.output.gain.value ? "bi-volume-up-fill" : "bi-volume-mute-fill");
    const muteLabel = p.output.gain.value ? "muteTrailer" : "unmuteTrailer";
    muteButton.dataset.hint = muteLabel;
    muteButton.setAttribute("aria-label", labels[muteLabel]);
}

async function loadSound(p, url) {
    const response = await getResponse(url, p.abort.signal);
    return p.context.decodeAudioData(await response.arrayBuffer());
}

function addSound(context, output, buffer, start, offset, duration, volume, fadeIn, fadeOut) {
    const source = context.createBufferSource();
    const gain = context.createGain();
    source.buffer = buffer;
    source.connect(gain).connect(output);
    const end = start + duration;
    gain.gain.setValueAtTime(0, start);
    gain.gain.linearRampToValueAtTime(volume, start + fadeIn);
    gain.gain.setValueAtTime(volume, end - fadeOut);
    gain.gain.linearRampToValueAtTime(0, end);
    source.start(start, offset, duration);
}

async function mixSound(p, music, effects) {
    const plan = p.movie.trailer;
    const context = new OfflineAudioContext(2, Math.ceil(plan.duration * p.context.sampleRate), p.context.sampleRate);
    const limiter = context.createDynamicsCompressor();
    limiter.threshold.value = -1;
    limiter.knee.value = 0;
    limiter.ratio.value = 20;
    limiter.connect(context.destination);
    addSound(context, limiter, music, 0, 0, plan.duration, .9, .15, .6);
    for (const cue of plan.sounds) {
        const fade = Math.min(.24, cue.duration / 3);
        addSound(context, limiter, effects.get(cue.url), cue.start, cue.offset, cue.duration, cue.volume, fade, fade);
    }
    return context.startRendering();
}

function setPlan(p, movie) {
    p.movie = movie;
    let start = 0;
    p.clips = movie.trailer.clips.map(clip => {
        const item = { ...clip, start, end: start + clip.frames / movie.fps, fade: clip.overlap / movie.fps };
        start = item.end;
        return item;
    });
    progress.max = movie.trailer.duration;
    visual.style.fontFamily = movie.look.font + ", Arial, sans-serif";
    for (const video of videos) video.style.filter = grades[movie.trailer.colorGrade] || "";
    const name = movie.look.uppercase ? movie.title.toUpperCase() : movie.title;
    title.firstElementChild.textContent = name;
    title.firstElementChild.style.fontSize = Math.min(movie.look.titleSize, 1112 / (Math.min(name.length, 24) * .62)) / 12.8 + "cqw";
    title.firstElementChild.style.letterSpacing = movie.look.tracking / 12.8 + "cqw";
    const accent = movie.look.accent.match(/../g).reverse().join("");
    title.lastElementChild.style.color = "#" + accent;
    title.lastElementChild.textContent = movie.genre + "  ·  " + movie.year;
}

async function playTrailer(preview) {
    if (player) stopTrailer();
    const context = new AudioContext();
    const output = context.createGain();
    output.connect(context.destination);
    const p = player = {
        context, output, abort: new AbortController(), position: 0, revision: 0,
        layers: videos.map(video => ({ video, index: -1 }))
    };
    visual.style.backgroundImage = "url(" + preview.querySelector("img").src + ")";
    caption.hidden = title.hidden = controls.hidden = true;
    showStatus(labels.rendering, true);
    trailer.showModal();

    try {
        await context.resume();
        const scoreUrl = new URL(preview.dataset.url, location.href);
        scoreUrl.pathname = "/api/movies/score";
        const plan = getResponse(preview.dataset.url, p.abort.signal).then(r => r.json()).then(movie => {
            if (player !== p) throw new DOMException("Closed", "AbortError");
            setPlan(p, movie);
            const first = prepareClip(p, 0);
            preload(p, 1);
            const urls = [...new Set(movie.trailer.sounds.map(cue => cue.url))];
            const effects = Promise.all(urls.map(async url => [url, await loadSound(p, url)]));
            return Promise.all([first, effects]);
        });
        const [music, [, effects]] = await Promise.all([loadSound(p, scoreUrl), plan]);
        p.buffer = await mixSound(p, music, new Map(effects));
        if (player !== p) return;
        controls.hidden = false;
        visual.style.backgroundImage = "";
        await playFrom(p, 0);
    } catch (error) {
        showTrailerError(p, error);
    }
}

function waitVideo(video, ready, signal) {
    if (signal.aborted) return Promise.reject(signal.reason);
    if (ready()) return Promise.resolve();
    return new Promise((resolve, reject) => {
        const events = ["loadedmetadata", "loadeddata", "canplay", "seeked", "progress"];
        const timer = setTimeout(() => finish(new Error("Video load timeout")), 20000);
        const check = () => { if (ready()) finish(); };
        const failed = () => finish(new Error("Video load failed"));
        const cancel = () => finish(signal.reason);
        function finish(error) {
            clearTimeout(timer);
            for (const event of events) video.removeEventListener(event, check);
            video.removeEventListener("error", failed);
            signal.removeEventListener("abort", cancel);
            if (error) reject(error); else resolve();
        }
        for (const event of events) video.addEventListener(event, check);
        video.addEventListener("error", failed);
        signal.addEventListener("abort", cancel, { once: true });
        check();
    });
}

function prepareClip(p, index) {
    const clip = p.clips[index];
    if (!clip) return Promise.resolve();
    const layer = p.layers[index % 2];
    if (layer.index === index) return layer.pending;
    layer.abort?.abort();
    layer.abort = new AbortController();
    layer.index = index;
    layer.ready = false;
    const { video } = layer;
    const signal = layer.abort.signal;
    video.pause();
    video.style.opacity = 0;
    video.src = clip.videoUrl;
    video.load();
    video.style.transform = "scale(" + clip.zoom + ")";
    layer.pending = (async () => {
        await waitVideo(video, () => video.readyState >= 1, signal);
        video.playbackRate = clip.playbackRate;
        video.currentTime = clip.startTime;
        await waitVideo(video, () => !video.seeking && video.readyState >= 2, signal);
        layer.ready = true;
    })();
    return layer.pending;
}

function preload(p, index) {
    prepareClip(p, index).catch(() => {});
}

function activeClips(p, time) {
    const index = p.clips.findLastIndex(clip => clip.start <= time);
    if (time >= p.movie.trailer.titleStart || index < 0) return [];
    const clip = p.clips[index];
    return index > 0 && time < clip.start + clip.fade ? [index - 1, index] : [index];
}

async function seekClip(p, index, time) {
    await prepareClip(p, index);
    const layer = p.layers[index % 2];
    const clip = p.clips[index];
    const target = clip.startTime + (time - clip.start) * clip.playbackRate;
    if (Math.abs(layer.video.currentTime - target) > .04) layer.video.currentTime = target;
    await waitVideo(layer.video, () => !layer.video.seeking && layer.video.readyState >= 2, layer.abort.signal);
}

function pausePlayback(p) {
    if (p.running) p.position = clock(p);
    p.running = false;
    cancelAnimationFrame(p.frame);
    for (const { video } of p.layers) video.pause();
    if (p.source) {
        p.source.stop();
        p.source.disconnect();
        p.source = null;
    }
}

async function playFrom(p, time, resume = true) {
    const revision = ++p.revision;
    pausePlayback(p);
    p.position = Math.min(time, p.movie.trailer.duration);
    p.loading = true;
    showStatus(labels.rendering, true);
    updateControls(p);
    try {
        const active = activeClips(p, p.position);
        await Promise.all(active.map(index => seekClip(p, index, p.position)));
        if (player !== p || revision !== p.revision) return;
        paint(p, p.position, active, false);
        if (resume) {
            await p.context.resume();
            if (player !== p || revision !== p.revision) return;
            p.source = p.context.createBufferSource();
            p.source.buffer = p.buffer;
            p.source.connect(p.output);
            p.startedAt = p.context.currentTime - p.position;
            p.source.start(0, p.position);
            p.running = true;
            p.frame = requestAnimationFrame(() => tick(p));
        }
        p.loading = false;
        trailerStatus.hidden = true;
        updateControls(p);
    } catch (error) {
        if (revision === p.revision) showTrailerError(p, error);
    }
}

function showText(p, time, index) {
    const plan = p.movie.trailer;
    title.hidden = index !== undefined;
    caption.hidden = true;
    if (index === undefined) {
        const passed = time - plan.titleStart;
        const motion = Math.max(0, 1 - passed / .35);
        title.firstElementChild.style.transform = plan.titleAnimation === "rise" ? "translateY(" + motion * 25 + "px)" : "";
        title.firstElementChild.style.filter = plan.titleAnimation === "focus" ? "blur(" + motion * 8 + "px)" : "";
        title.firstElementChild.style.opacity = Math.max(0, Math.min(1, passed / .18, (plan.duration - time) / .24));
        title.lastElementChild.style.opacity = Math.max(0, Math.min(1, (passed - .45) / .18, (plan.duration - time) / .18));
        return;
    }
    const clip = p.clips[index];
    const opacity = Math.min(1, (time - clip.start - .12) / .1, (clip.end - .08 - time) / .1);
    if (!clip.caption || opacity <= 0) return;
    caption.hidden = false;
    caption.textContent = clip.caption;
    caption.style.opacity = opacity;
    caption.style.fontSize = Math.max(24, Math.min(54, 550 / (clip.caption.length * .62))) / 12.8 + "cqw";
    caption.classList.toggle("caption-right", !clip.captionLeft);
    caption.classList.toggle("caption-lower", clip.captionLower);
    caption.classList.toggle("caption-shade", clip.captionDetail > .48);
}

function paint(p, time, active, running) {
    const index = active.at(-1);
    const clip = p.clips[index];
    const fade = Math.max(0, Math.min(1, time / .15, (p.movie.trailer.titleStart - time) / .24));
    for (const layer of p.layers) {
        const { video } = layer;
        if (!active.includes(layer.index)) {
            video.pause();
            video.style.opacity = 0;
            continue;
        }
        const current = layer.index === index;
        const blend = current && active.length === 2 ? Math.min(1, (time - clip.start) / clip.fade) : 1;
        video.style.zIndex = current ? 2 : 1;
        video.style.opacity = fade * blend;
        if (!running) continue;
        const part = p.clips[layer.index];
        const target = part.startTime + (time - part.start) * part.playbackRate;
        if (!video.seeking && Math.abs(video.currentTime - target) > .25) video.currentTime = target;
        if (video.paused) video.play().catch(error => showTrailerError(p, error));
    }
    showText(p, time, index);
    if (active.length === 1) preload(p, index + 1);
}

function tick(p) {
    if (player !== p || !p.running) return;
    const time = clock(p);
    if (time >= p.movie.trailer.duration) {
        trailer.close();
        return;
    }
    const active = activeClips(p, time);
    const waiting = active.some(index => {
        const layer = p.layers[index % 2];
        return layer.index !== index || !layer.ready || layer.video.readyState < 2;
    });
    if (waiting) {
        playFrom(p, time);
        return;
    }
    paint(p, time, active, true);
    updateControls(p);
    p.frame = requestAnimationFrame(() => tick(p));
}

function showTrailerError(p, error) {
    if (player !== p || error.name === "AbortError") return;
    pausePlayback(p);
    p.loading = false;
    controls.hidden = true;
    showStatus(labels.trailerError, false);
    console.error(error);
}

function stopTrailer() {
    const p = player;
    if (!p) return;
    player = undefined;
    pausePlayback(p);
    p.abort.abort();
    for (const layer of p.layers) {
        layer.abort?.abort();
        layer.video.removeAttribute("src");
        layer.video.style.opacity = 0;
        layer.video.load();
    }
    p.context.close();
}

playButton.onclick = () => {
    const p = player;
    if (!p?.buffer || p.loading) return;
    if (p.running) {
        pausePlayback(p);
        updateControls(p);
    } else playFrom(p, p.position);
};
muteButton.onclick = () => {
    if (!player) return;
    player.output.gain.value = player.output.gain.value ? 0 : 1;
    updateControls(player);
};
progress.oninput = () => {
    const p = player;
    if (!p?.buffer) return;
    if (!p.seeking) {
        p.resumeAfterSeek = p.running;
        p.seeking = true;
        ++p.revision;
        pausePlayback(p);
    }
    p.position = Number(progress.value);
    updateControls(p);
};
progress.onchange = () => {
    const p = player;
    if (!p?.buffer) return;
    p.seeking = false;
    playFrom(p, Number(progress.value), p.resumeAfterSeek);
};
trailer.querySelector(".btn-close").onclick = () => trailer.close();
trailer.onclose = () => { if (!trailer.open) stopTrailer(); };
