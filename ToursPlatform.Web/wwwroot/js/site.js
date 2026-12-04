document.addEventListener("DOMContentLoaded", () => {
  // -1. Auto-refresco en vivo de marca y colores cuando el administrador guarda cambios en el panel
  (() => {
    let versionActual = null;
    const checkBrand = async () => {
      if (document.visibilityState !== "visible") return;
      try {
        const r = await fetch("/proxy/config-version", { cache: "no-store" });
        if (!r.ok) return;
        const d = await r.json();
        if (!d?.version) return;
        if (versionActual === null) {
          versionActual = d.version;
          return;
        }
        if (d.version !== versionActual) {
          versionActual = d.version;
          const root = document.documentElement.style;
          if (d.primario) root.setProperty("--color-primario", d.primario);
          if (d.secundario) root.setProperty("--color-secundario", d.secundario);
          if (d.acento) root.setProperty("--color-acento", d.acento);
          if (d.fondo) root.setProperty("--color-fondo", d.fondo);
          if (d.texto) root.setProperty("--color-texto", d.texto);
          // Si el usuario no está escribiendo en un formulario, recarga limpia para actualizar logo/textos/video
          const tag = document.activeElement?.tagName;
          if (tag !== "INPUT" && tag !== "TEXTAREA" && tag !== "SELECT") {
            window.location.reload();
          }
        }
      } catch { }
    };
    checkBrand();
    setInterval(checkBrand, 6000);
  })();

  // 0. Reproducción automática al entrar en pantalla y pausa automática al salir (Video HTML5 + YouTube/Vimeo)
  if ("IntersectionObserver" in window) {
    // a) Videos subidos / MP4 directos (<video data-autoplay-scroll>)
    const videoObs = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        const vid = entry.target;
        if (entry.isIntersecting) {
          vid.play().catch(() => {});
        } else {
          vid.pause();
        }
      });
    }, { threshold: 0.45 });
    document.querySelectorAll("video[data-autoplay-scroll]").forEach((v) => videoObs.observe(v));

    // b) Videos YouTube / Vimeo (crea el iframe al entrar en pantalla y reproduce/pausa vía postMessage)
    const iframeObs = new IntersectionObserver((entries) => {
      entries.forEach((entry) => {
        const box = entry.target;
        const provider = box.getAttribute("data-autoplay-iframe");
        let iframe = box.querySelector("iframe");

        if (entry.isIntersecting) {
          if (!iframe) {
            iframe = document.createElement("iframe");
            iframe.src = box.getAttribute("data-embed");
            iframe.allow = "autoplay; fullscreen; picture-in-picture";
            iframe.allowFullscreen = true;
            iframe.className = "w-100 h-100 border-0";
            box.replaceChildren(iframe);
          } else if (iframe.contentWindow) {
            if (provider === "youtube")
              iframe.contentWindow.postMessage('{"event":"command","func":"playVideo","args":""}', "*");
            else if (provider === "vimeo")
              iframe.contentWindow.postMessage('{"method":"play"}', "*");
          }
        } else if (iframe && iframe.contentWindow) {
          if (provider === "youtube")
            iframe.contentWindow.postMessage('{"event":"command","func":"pauseVideo","args":""}', "*");
          else if (provider === "vimeo")
            iframe.contentWindow.postMessage('{"method":"pause"}', "*");
        }
      });
    }, { threshold: 0.45 });
    document.querySelectorAll("[data-autoplay-iframe]").forEach((b) => iframeObs.observe(b));
  }

  // 1. Calendario interactivo de disponibilidad conectado en vivo a /proxy/disponibilidad/{tourId}
  const calRoot = document.getElementById("booking-calendar");
  if (calRoot) {
    const tourId = calRoot.dataset.tourId;
    const isEn = calRoot.dataset.lang === "en";
    const grid = document.getElementById("cal-grid");
    const monthLabel = document.getElementById("cal-month-label");
    const slotsBox = document.getElementById("cal-slots");
    const fechaInput = document.getElementById("inp-fecha");
    const horaInput = document.getElementById("inp-hora");
    const selectedSummary = document.getElementById("cal-selected-summary");

    const mesesEs = ["Enero","Febrero","Marzo","Abril","Mayo","Junio","Julio","Agosto","Septiembre","Octubre","Noviembre","Diciembre"];
    const mesesEn = ["January","February","March","April","May","June","July","August","September","October","November","December"];

    const now = new Date();
    let curYear = now.getFullYear();
    let curMonth = now.getMonth() + 1;
    let diasCache = [];
    let selectedCupos = 0;

    const adultosInp = document.getElementById("inp-adultos");
    const ninosInp = document.getElementById("inp-ninos");
    const paxAlert = document.getElementById("pax-limit-alert");
    const submitBtn = document.getElementById("btn-reservar-submit");

    const validateCapacity = () => {
      if (!adultosInp || !ninosInp) return;
      const a = Math.max(1, parseInt(adultosInp.value || "1", 10));
      const n = Math.max(0, parseInt(ninosInp.value || "0", 10));
      const totalPax = a + n;

      if (selectedCupos <= 0) {
        if (submitBtn) submitBtn.disabled = true;
        if (paxAlert) {
          paxAlert.textContent = isEn ? "No seats available for this date/time." : "No hay cupos disponibles para este horario.";
          paxAlert.classList.remove("d-none");
        }
        return;
      }

      adultosInp.max = String(Math.max(1, selectedCupos - n));
      ninosInp.max = String(Math.max(0, selectedCupos - a));

      if (totalPax > selectedCupos) {
        if (submitBtn) submitBtn.disabled = true;
        if (paxAlert) {
          paxAlert.textContent = isEn
            ? `Only ${selectedCupos} seat(s) left for this time slot. Reduce guests to continue.`
            : `Solo quedan ${selectedCupos} cupo(s) disponibles para esta hora. Reduce la cantidad de personas para continuar.`;
          paxAlert.classList.remove("d-none");
        }
      } else {
        if (submitBtn) submitBtn.disabled = false;
        if (paxAlert) paxAlert.classList.add("d-none");
      }
    };

    adultosInp?.addEventListener("input", validateCapacity);
    ninosInp?.addEventListener("input", validateCapacity);

    const renderSlots = (diaObj) => {
      if (!diaObj) return;
      fechaInput.value = diaObj.fecha;
      slotsBox.innerHTML = "";
      selectedCupos = 0;
      let firstAvailable = null;

      diaObj.salidas.forEach((s) => {
        const btn = document.createElement("button");
        btn.type = "button";
        btn.className = "slot-btn flex-fill";
        btn.disabled = s.cupos <= 0;
        const rango = s.horaFin ? `${s.hora} – ${s.horaFin}` : s.hora;
        const label = s.cupos > 0
          ? (isEn ? `${s.cupos} seats · ${s.guiasLibres} guide(s)` : `${s.cupos} cupos · ${s.guiasLibres} guía(s)`)
          : (s.motivo || (isEn ? "Sold out" : "Agotado"));
        btn.innerHTML = `<div><i class="bi bi-clock me-1"></i>${rango}</div><small class="text-muted fw-normal">${label}</small>`;
        btn.addEventListener("click", () => {
          slotsBox.querySelectorAll(".slot-btn").forEach((b) => b.classList.remove("active"));
          btn.classList.add("active");
          horaInput.value = s.hora;
          selectedCupos = s.cupos;
          if (selectedSummary) {
            selectedSummary.textContent = isEn
              ? `Selected: ${diaObj.fecha} (${rango}) · Max ${s.cupos} seat(s)`
              : `Seleccionado: ${diaObj.fecha} (${rango}) · Máx. ${s.cupos} cupo(s)`;
          }
          validateCapacity();
        });
        slotsBox.appendChild(btn);
        if (!firstAvailable && s.cupos > 0) firstAvailable = btn;
      });
      if (firstAvailable) firstAvailable.click();
      else validateCapacity();
    };

    const loadMonth = async () => {
      monthLabel.textContent = `${(isEn ? mesesEn : mesesEs)[curMonth - 1]} ${curYear}`;
      grid.innerHTML = `<div class="small text-muted py-3" style="grid-column:1/-1">${isEn ? "Loading..." : "Cargando..."}</div>`;
      try {
        const resp = await fetch(`/proxy/disponibilidad/${tourId}?anio=${curYear}&mes=${curMonth}`);
        const env = await resp.json();
        diasCache = env?.datos?.dias || [];
      } catch {
        diasCache = [];
      }

      grid.innerHTML = "";
      const firstDow = new Date(curYear, curMonth - 1, 1).getDay(); // 0=Dom
      for (let i = 0; i < firstDow; i++) grid.appendChild(document.createElement("div"));

      let firstAvailBtn = null;
      diasCache.forEach((d) => {
        const btn = document.createElement("button");
        btn.type = "button";
        btn.className = "cal-day";
        btn.disabled = !d.disponible;
        btn.innerHTML = `${d.dia}${d.disponible ? '<div class="cal-dot"></div>' : ""}`;
        btn.addEventListener("click", () => {
          grid.querySelectorAll(".cal-day").forEach((b) => b.classList.remove("selected"));
          btn.classList.add("selected");
          renderSlots(d);
        });
        grid.appendChild(btn);
        if (!firstAvailBtn && d.disponible) firstAvailBtn = btn;
      });
      if (firstAvailBtn) firstAvailBtn.click();
    };

    document.getElementById("cal-prev")?.addEventListener("click", () => {
      curMonth--;
      if (curMonth < 1) { curMonth = 12; curYear--; }
      loadMonth();
    });
    document.getElementById("cal-next")?.addEventListener("click", () => {
      curMonth++;
      if (curMonth > 12) { curMonth = 1; curYear++; }
      loadMonth();
    });

    loadMonth();
  }

  // 2. Calculadora de precio en vivo
  const adultosEl = document.getElementById("inp-adultos");
  const ninosEl = document.getElementById("inp-ninos");
  const totalEl = document.getElementById("live-total");
  if (adultosEl && ninosEl && totalEl) {
    const pAdulto = parseFloat(totalEl.dataset.precioAdulto || "0");
    const pNino = parseFloat(totalEl.dataset.precioNino || pAdulto);
    const moneda = totalEl.dataset.moneda || "USD";
    const recalc = () => {
      const a = Math.max(1, parseInt(adultosEl.value || "1", 10));
      const n = Math.max(0, parseInt(ninosEl.value || "0", 10));
      totalEl.textContent = `$${(a * pAdulto + n * pNino).toFixed(2)} ${moneda}`;
    };
    adultosEl.addEventListener("input", recalc);
    ninosEl.addEventListener("input", recalc);
    recalc();
  }

  // 3. Cálculo de distancia aproximada desde la ubicación del turista
  const btn = document.querySelector("[data-calc-route]");
  const out = document.getElementById("route-estimate-output");
  if (btn && out) {
    btn.addEventListener("click", () => {
      if (!navigator.geolocation) { out.textContent = "Geolocalización no disponible."; return; }
      out.textContent = "Calculando ruta...";
      navigator.geolocation.getCurrentPosition(async (pos) => {
        try {
          const resp = await fetch("/proxy/ruta", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({
              origenLat: pos.coords.latitude,
              origenLng: pos.coords.longitude,
              tourId: Number(btn.getAttribute("data-tour-id"))
            })
          });
          if (!resp.ok) { out.textContent = "No se pudo calcular la ruta."; return; }
          const d = await resp.json();
          out.textContent = `Distancia aprox.: ${d.distanciaKm} km (~${d.duracionMinutos} min en vehículo).`;
        } catch {
          out.textContent = "Error al calcular la ruta.";
        }
      }, () => { out.textContent = "Permiso de ubicación denegado."; });
    });
  }
});
