(() => {
    const input = document.getElementById("header-search-input");
    const dropdown = document.getElementById("header-search-dropdown");
    const wrapper = document.getElementById("header-search-wrapper");

    if (!input || !dropdown || !wrapper) return;

    let debounceTimer = null;
    let activeController = null;

    const formatIdr = (amount) => "Rp " + Number(amount || 0).toLocaleString("id-ID");

    const escapeHtml = (str) =>
        String(str ?? "")
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");

    const hideDropdown = () => {
        dropdown.classList.add("hidden");
        dropdown.innerHTML = "";
    };

    const renderSuggestions = (items, query) => {
        if (!items.length) {
            dropdown.innerHTML = `
                <div class="px-4 py-3 text-xs text-slate-500">
                    No quick matches for "<span class="font-semibold text-slate-700">${escapeHtml(query)}</span>". Press Enter for full search.
                </div>`;
            dropdown.classList.remove("hidden");
            return;
        }

        const rows = items.map((item) => {
            const thumb = item.imageUrl
                ? `<img src="${escapeHtml(item.imageUrl)}" alt="${escapeHtml(item.name)}" class="h-10 w-10 rounded-lg object-cover bg-slate-100 shrink-0" />`
                : `<div class="h-10 w-10 rounded-lg bg-indigo-50 text-indigo-600 font-bold text-xs flex items-center justify-center shrink-0">${escapeHtml(item.name.slice(0, 1).toUpperCase())}</div>`;

            return `
                <a href="/Home/Details/${item.id}" class="flex items-center justify-between gap-3 px-3.5 py-2.5 hover:bg-indigo-50/70 transition border-b border-slate-100 last:border-b-0">
                    <div class="flex items-center gap-3 min-w-0">
                        ${thumb}
                        <div class="min-w-0">
                            <p class="text-sm font-medium text-slate-900 truncate">${escapeHtml(item.name)}</p>
                            <p class="text-[11px] text-slate-500 truncate">${escapeHtml(item.category)}</p>
                        </div>
                    </div>
                    <span class="text-xs font-semibold text-slate-900 whitespace-nowrap">${formatIdr(item.price)}</span>
                </a>`;
        }).join("");

        const seeAllLink = `
            <a href="/Home/Search?q=${encodeURIComponent(query)}" class="block bg-slate-50 px-3.5 py-2 text-center text-xs font-semibold text-indigo-600 hover:bg-indigo-100/60 transition">
                See all results for "${escapeHtml(query)}"
            </a>`;

        dropdown.innerHTML = rows + seeAllLink;
        dropdown.classList.remove("hidden");
    };

    input.addEventListener("input", () => {
        const query = input.value.trim();
        clearTimeout(debounceTimer);

        if (!query) {
            if (activeController) activeController.abort();
            hideDropdown();
            return;
        }

        debounceTimer = setTimeout(async () => {
            if (activeController) activeController.abort();
            activeController = new AbortController();

            try {
                const res = await fetch(`/Home/SearchSuggestions?q=${encodeURIComponent(query)}`, {
                    signal: activeController.signal
                });
                if (!res.ok) return;
                const data = await res.json();
                renderSuggestions(data, query);
            } catch (err) {
                if (err.name !== "AbortError") {
                    console.error("Search suggestion error:", err);
                }
            }
        }, 200);
    });

    document.addEventListener("click", (e) => {
        if (!wrapper.contains(e.target)) {
            hideDropdown();
        }
    });

    input.addEventListener("keydown", (e) => {
        if (e.key === "Escape") {
            hideDropdown();
        }
    });
})();