// 덱으로 그림(덱 일람, 2차원 코드)을 만듭니다. 그 창을 처음 열 때 app.js가 받습니다.
// 템플릿은 mood(대표 카드를 흐린 배경), holo(홀로그램), poster(에너지 색 포스터), simple(장식 없음)입니다. 고르는 화면은 DeckImageDialog.razor에 있습니다.
(() => {
    const cardHeight = width => Math.round(width * 512 / 367);
    const fontOf = (weight, size) => `${weight} ${size}px "Pretendard Variable", "Malgun Gothic", sans-serif`;
    // 캔버스에 그린 뒤 파일로 뽑으려면 CORS로 받아야 합니다. 10초 안에 응답이 없으면 실패로 봅니다.
    const loadImage = url => new Promise((resolve, reject) => {
        const image = new Image();
        const timer = setTimeout(() => { image.src = ''; reject(new Error('시간 초과')); }, 10000);
        image.crossOrigin = 'anonymous';
        image.referrerPolicy = 'no-referrer';
        image.onload = () => { clearTimeout(timer); resolve(image); };
        image.onerror = () => { clearTimeout(timer); reject(new Error('그림을 받지 못했습니다.')); };
        image.src = url;
    });
    // sources는 카드마다 차례로 시도할 그림 주소입니다. 모두 실패한 카드는 null입니다. 그림에 쓸 글자의 글꼴도 함께 준비합니다.
    const loadCards = async (sources, letters) => {
        const loadFirst = async urls => { for (const url of urls) try { return await loadImage(url); } catch { } return null; };
        // 같은 카드 2장은 한 번만 받습니다.
        const loading = new Map();
        for (const urls of sources) if (!loading.has(urls[0])) loading.set(urls[0], loadFirst(urls));
        const images = await Promise.all(sources.map(urls => loading.get(urls[0])));
        await document.fonts.load(fontOf(700, 24), letters).catch(() => { });
        return images;
    };
    const painter = (width, height, background) => {
        const canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        const g = canvas.getContext('2d');
        g.fillStyle = background;
        g.fillRect(0, 0, width, height);
        g.textBaseline = 'middle';
        const text = (value, x, y, weight, size, color, align = 'left', max) => {
            g.font = fontOf(weight, size);
            g.fillStyle = color;
            g.textAlign = align;
            g.fillText(value, x, y, max);
        };
        // 띄어쓰기에서 줄을 바꾸고, 한 단어가 한 줄보다 길면 글자 사이에서 바꿉니다.
        const wrap = (value, max) => {
            const lines = [];
            let line = '';
            for (const letter of value) {
                if (!line || g.measureText(line + letter).width <= max) { line += letter; continue; }
                const space = letter === ' ' ? line.length : line.lastIndexOf(' ');
                lines.push(space > 0 ? line.slice(0, space) : line);
                line = ((space > 0 ? line.slice(space + 1) : '') + letter).trimStart();
            }
            return [...lines, line];
        };
        return {
            g, height, text,
            image: (image, x, y) => g.drawImage(image, x, y),
            // 조금 줄여 한 줄에 들어가면 한 줄로, 아니면 maxLines줄에 들어가는 가장 큰 글자로 씁니다. 가장 작은 크기로도 넘치면 마지막 줄을 눌러 담습니다.
            fit: (value, max, sizes, maxLines, weight = 800) => {
                const tries = sizes.map(size => {
                    g.font = fontOf(weight, size);
                    return { size, lines: wrap(value, max) };
                });
                const { size, lines: all } = tries.slice(0, -1).find(t => t.lines.length === 1) ?? tries.find(t => t.lines.length <= maxLines) ?? tries.at(-1);
                const lines = all.length > maxLines ? [...all.slice(0, maxLines - 1), all.slice(maxLines - 1).join(' ')] : all;
                return { lines, size, max, height: Math.round(lines.length * size * 1.25) };
            },
            lines: ({ lines, size, max }, x, y, align) => lines.forEach((line, i) => text(line, x, y + (i + .5) * size * 1.25, 800, size, '#15171c', align, max)),
            // 그림을 받지 못한 카드는 이름을 적은 회색 칸으로 둡니다.
            card: (image, name, x, y, w) => {
                const h = cardHeight(w);
                g.save();
                g.beginPath();
                g.roundRect(x, y, w, h, w * .045);
                if (image) {
                    g.clip();
                    g.drawImage(image, x, y, w, h);
                } else {
                    g.fillStyle = '#e2e5ea';
                    g.fill();
                    text(name, x + w / 2, y + h / 2, 700, 24, '#15171c', 'center', w - 24);
                }
                g.restore();
            },
            // 에너지 색은 화면과 같은 CSS 값을 씁니다.
            energies: (energies, shapes, left, y, size) => {
                const probe = document.body.appendChild(document.createElement('span'));
                energies.forEach((energy, i) => {
                    const x = left + i * (size + 12);
                    probe.className = energy;
                    g.fillStyle = getComputedStyle(probe).getPropertyValue('--element');
                    g.beginPath();
                    g.arc(x + size / 2, y + size / 2, size / 2, 0, Math.PI * 2);
                    g.fill();
                    g.save();
                    g.translate(x + size * .17, y + size * .17);
                    g.scale(size * .66 / 24, size * .66 / 24);
                    g.fillStyle = '#fff';
                    g.fill(new Path2D(shapes[i]), 'evenodd');
                    g.restore();
                });
                probe.remove();
            },
            toUrl: async () => {
                const blob = await new Promise(resolve => canvas.toBlob(resolve, 'image/png'));
                if (!blob) throw new Error('PNG를 만들지 못했습니다.');
                return URL.createObjectURL(blob);
            },
        };
    };

    // 배경에 쓰는 밝은 에너지 색. 에너지 표시는 화면과 같은 CSS 색을 씁니다.
    const vivid = { grass: '#27b35a', fire: '#ff5533', water: '#2388ff', lightning: '#ffbe0b', psychic: '#a04dff', fighting: '#e0763a', darkness: '#3a3f63', metal: '#8299ad' };
    const rgb = hex => [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16));
    const mix = (from, to, amount) => { const a = rgb(from), b = rgb(to); return `#${a.map((v, i) => Math.round(v + (b[i] - v) * amount).toString(16).padStart(2, '0')).join('')}`; };
    const clear = (hex, alpha) => `rgba(${rgb(hex).join()},${alpha})`;
    // 같은 덱은 언제 그려도 같은 그림이 되도록 정해진 순서의 난수를 씁니다.
    const randomOf = seed => () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 4294967296; };
    const glow = (g, x, y, radius, color, alpha) => {
        const light = g.createRadialGradient(x, y, 0, x, y, radius);
        light.addColorStop(0, clear(color, alpha));
        light.addColorStop(.5, clear(color, alpha * .45));
        light.addColorStop(1, clear(color, 0));
        g.fillStyle = light;
        g.fillRect(x - radius, y - radius, radius * 2, radius * 2);
    };
    const slope = (g, x0, y0, x1, y1, colors) => {
        const fill = g.createLinearGradient(x0, y0, x1, y1);
        colors.forEach((color, i) => fill.addColorStop(i / (colors.length - 1), color));
        return fill;
    };
    // 필름처럼 고운 알갱이. 넓은 그러데이션에 띠가 생기는 것도 막습니다.
    const grain = (g, width, height, strength) => {
        const tile = document.createElement('canvas'), random = randomOf(7);
        tile.width = tile.height = 160;
        const t = tile.getContext('2d'), dots = t.createImageData(160, 160);
        for (let i = 0; i < dots.data.length; i += 4) {
            dots.data[i] = dots.data[i + 1] = dots.data[i + 2] = random() < .5 ? 0 : 255;
            dots.data[i + 3] = random() * strength;
        }
        t.putImageData(dots, 0, 0);
        g.fillStyle = g.createPattern(tile, 'repeat');
        g.fillRect(0, 0, width, height);
    };
    // 카드의 일러스트 부분을 화면에 꽉 차게 흐려 그립니다. Safari에는 캔버스 흐림(filter)이 없어 작게 줄였다가 두 배씩 키웁니다.
    const blurred = (g, image, width, height) => {
        const shape = w => { const c = document.createElement('canvas'); c.width = w; c.height = Math.round(w * height / width); return c; };
        const draw = (to, from, ...area) => { const t = to.getContext('2d'); t.imageSmoothingQuality = 'high'; t.drawImage(from, ...area, 0, 0, to.width, to.height); return to; };
        const artW = image.naturalWidth * .84, artH = image.naturalHeight * .36, w = Math.min(artW, artH * width / height), h = w * height / width;
        let now = draw(shape(96), image, image.naturalWidth * .08 + (artW - w) / 2, image.naturalHeight * .12 + (artH - h) / 2, w, h);
        const resize = size => { now = draw(shape(size), now, 0, 0, now.width, now.height); };
        [40, 12].forEach(resize);
        // 흐리면 색이 섞여 탁해지므로, 가장 작을 때 채도를 올립니다.
        const t = now.getContext('2d'), dots = t.getImageData(0, 0, now.width, now.height), d = dots.data;
        for (let i = 0; i < d.length; i += 4) {
            const gray = d[i] * .3 + d[i + 1] * .59 + d[i + 2] * .11;
            for (let k = i; k < i + 3; k++) d[k] = gray + (d[k] - gray) * 1.7;
        }
        t.putImageData(dots, 0, 0);
        [24, 48, 96, 192, 384].forEach(resize);
        g.imageSmoothingQuality = 'high';
        g.drawImage(now, 0, 0, width, height);
    };
    const star = (g, x, y, size) => {
        g.beginPath();
        for (let i = 0; i < 4; i++) {
            const a = i * Math.PI / 2, b = a + Math.PI / 4;
            g.lineTo(x + Math.cos(a) * size, y + Math.sin(a) * size);
            g.lineTo(x + Math.cos(b) * size * .16, y + Math.sin(b) * size * .16);
        }
        g.closePath();
        g.fill();
    };

    // 템플릿마다 배경(back), 카드가 놓이는 판(board), 카드 테두리와 그림자(card), 제목 글자(title)를 정합니다.
    const templates = {
        mood: {
            soft: 'rgba(255,255,255,.75)',
            back: (g, w, h, { hero, colors }) => {
                g.fillStyle = slope(g, 0, 0, w, h, [mix(colors[0], '#000000', .3), mix(colors.at(-1), '#000000', .6)]);
                g.fillRect(0, 0, w, h);
                if (hero) blurred(g, hero, w, h);
                g.globalCompositeOperation = 'screen';
                glow(g, w * .9, 0, w * .75, colors[0], .45);
                glow(g, 0, h, w * .8, colors.at(-1), .35);
                g.globalCompositeOperation = 'source-over';
                g.fillStyle = slope(g, 0, 0, 0, h, ['rgba(9,9,18,.3)', 'rgba(9,9,18,.42)', 'rgba(9,9,18,.66)']);
                g.fillRect(0, 0, w, h);
                grain(g, w, h, 20);
            },
            board: (g, x, y, w, h) => {
                g.beginPath();
                g.roundRect(x, y, w, h, 40);
                g.fillStyle = 'rgba(255,255,255,.09)';
                g.fill();
                g.strokeStyle = slope(g, x, y, x + w, y + h, ['rgba(255,255,255,.5)', 'rgba(255,255,255,.08)', 'rgba(255,255,255,.25)']);
                g.lineWidth = 2;
                g.stroke();
            },
            card: { shadow: [0, 14, 30, 'rgba(0,0,0,.5)'] },
            title: (g, write) => { g.shadowColor = 'rgba(0,0,0,.45)'; g.shadowBlur = 28; g.shadowOffsetY = 4; write('#fff'); },
        },
        holo: {
            soft: '#5a4b86',
            back: (g, w, h) => {
                g.fillStyle = slope(g, 0, 0, w, h, ['#ffe3f4', '#dfe6ff', '#d3fbf4', '#fff3d1', '#f6d9ff']);
                g.fillRect(0, 0, w, h);
                [[.08, .1, .5, '#ff8fd0', .7], [.95, .06, .55, '#7cc4ff', .75], [.5, .36, .5, '#ffffff', .8], [.02, .62, .5, '#79f0dc', .65], [1, .58, .5, '#c79bff', .7], [.3, .98, .55, '#ffd66e', .6], [.9, 1, .45, '#ff9ec4', .65]]
                    .forEach(([x, y, r, color, alpha]) => glow(g, x * w, y * h, r * w, color, alpha));
                // 필름이 휘어 생기는 빛줄기
                g.lineWidth = 1.5;
                for (let i = -14; i < 60; i++) {
                    g.strokeStyle = `rgba(255,255,255,${i % 5 ? .28 : .75})`;
                    g.beginPath();
                    for (let x = -20; x <= w + 20; x += 20) g.lineTo(x, i * 38 + x * .28 + Math.sin(x / w * 5 + i * .11) * 70);
                    g.stroke();
                }
                const random = randomOf(21);
                g.shadowColor = '#fff';
                g.shadowBlur = 18;
                g.fillStyle = '#fff';
                for (let i = 0; i < 26; i++) star(g, random() * w, random() * h, 8 + random() ** 3 * 44);
                g.shadowBlur = 0;
            },
            board: (g, x, y, w, h) => {
                g.beginPath();
                g.roundRect(x, y, w, h, 40);
                g.fillStyle = 'rgba(255,255,255,.5)';
                g.fill();
                g.strokeStyle = '#fff';
                g.lineWidth = 3;
                g.stroke();
            },
            card: { shadow: [0, 10, 24, 'rgba(92,58,168,.32)'], edge: 5, edgeColor: (g, w, h) => slope(g, 0, 0, w, h, ['#ff9fd6', '#a9c8ff', '#9ff3e2', '#ffe58f', '#d7a8ff']) },
            title: (g, write, x, y, w, h) => {
                g.lineJoin = 'round';
                g.strokeStyle = 'rgba(255,255,255,.9)';
                g.lineWidth = 14;
                write(null);
                write(slope(g, x, y, x + w, y + h, ['#5b2be0', '#c22fb4', '#ef4b7b']));
            },
        },
        poster: {
            soft: '#fff',
            back: (g, w, h, { colors, words }) => {
                const main = colors[0], other = colors[1] ?? mix(main, '#10121a', .45);
                g.fillStyle = main;
                g.fillRect(0, 0, w, h);
                g.fillStyle = other;
                g.beginPath();
                [[w * .62, 0], [w, 0], [w, h], [0, h], [0, h * .78]].forEach(([x, y]) => g.lineTo(x, y));
                g.fill();
                if (colors[2]) {
                    g.fillStyle = colors[2];
                    g.beginPath();
                    [[w, h * .55], [w, h], [w * .3, h]].forEach(([x, y]) => g.lineTo(x, y));
                    g.fill();
                }
                // 배경을 가로지르는 큰 글자
                g.save();
                g.translate(w / 2, h / 2);
                g.rotate(-.2);
                g.font = fontOf(900, 190);
                g.textAlign = 'center';
                g.lineWidth = 3;
                g.strokeStyle = 'rgba(255,255,255,.3)';
                const line = `${words}  `.repeat(Math.ceil(w * 1.6 / g.measureText(`${words}  `).width) + 1);
                for (let y = -h; y < h; y += 200) g.strokeText(line, Math.round(y / 200) % 2 ? 140 : -140, y);
                g.restore();
                // 인쇄물 같은 망점. 왼쪽 위에서 멀어질수록 작아집니다.
                g.fillStyle = 'rgba(16,18,26,.2)';
                g.beginPath();
                for (let y = 0, row = 0; y < h * .5; y += 18, row++) for (let x = row % 2 * 10; x < w * .8; x += 20) {
                    const r = 8.5 * (1 - Math.hypot(x / (w * .7), y / (h * .45)));
                    if (r > .8) { g.moveTo(x + r, y); g.arc(x, y, r, 0, Math.PI * 2); }
                }
                g.fill();
            },
            card: { shadow: [9, 9, 0, '#10121a'], edge: 6, edgeColor: () => '#fff' },
            // 줄마다 검은 띠를 깔고 살짝 기울입니다.
            title: null,
        },
    };

    // 템플릿용 그림판. painter의 글자·에너지 도구에 카드와 제목 꾸밈을 더합니다.
    const studio = (template, width, height, scene) => {
        const look = templates[template], p = painter(width, height, '#fff'), g = p.g;
        g.save();
        look.back(g, width, height, scene);
        g.restore();
        const card = (image, name, cx, cy, w, angle = 0) => {
            const h = cardHeight(w), [dx, dy, blur, color] = look.card.shadow, edge = look.card.edge ?? 0;
            g.save();
            g.translate(cx, cy);
            g.rotate(angle * Math.PI / 180);
            g.translate(-w / 2, -h / 2);
            g.save();
            g.shadowColor = color;
            g.shadowOffsetX = dx;
            g.shadowOffsetY = dy;
            g.shadowBlur = blur;
            g.fillStyle = edge ? look.card.edgeColor(g, w, h) : '#e2e5ea';
            g.beginPath();
            g.roundRect(-edge, -edge, w + edge * 2, h + edge * 2, w * .045 + edge);
            g.fill();
            g.restore();
            p.card(image, name, 0, 0, w);
            g.restore();
        };
        return {
            ...p, card,
            board: (x, y, w, h) => { g.save(); look.board?.(g, x, y, w, h); g.restore(); },
            // 대표 카드를 부채처럼 펼칩니다. 가운데 카드가 맨 위에 옵니다.
            fan: (cards, cx, cy, w, step, spread) => {
                const middle = (cards.length - 1) / 2;
                cards.map((c, i) => ({ ...c, off: i - middle })).sort((a, b) => Math.abs(b.off) - Math.abs(a.off))
                    .forEach(({ image, name, off }) => card(image, name, cx + off * step, cy + off * off * w * .07, w, cards.length === 1 ? 4 : off * spread));
            },
            title: (block, x, y, align) => {
                const { lines, size, max } = block, step = size * 1.25;
                g.save();
                g.font = fontOf(900, size);
                const widths = lines.map(line => Math.min(g.measureText(line).width, max)), wide = Math.max(...widths);
                if (look.title) {
                    g.textAlign = align;
                    look.title(g, fill => {
                        if (fill) g.fillStyle = fill;
                        lines.forEach((line, i) => g[fill ? 'fillText' : 'strokeText'](line, x, y + (i + .5) * step, max));
                    }, align === 'center' ? x - wide / 2 : x, y, wide, block.height);
                } else {
                    g.translate(x, y + block.height / 2);
                    g.rotate(-.035);
                    lines.forEach((line, i) => {
                        const left = align === 'center' ? -widths[i] / 2 : 0, top = i * step - block.height / 2;
                        g.fillStyle = '#10121a';
                        g.fillRect(left - size * .2, top, widths[i] + size * .4, step + 1);
                    });
                    g.textAlign = align;
                    g.fillStyle = '#fff';
                    lines.forEach((line, i) => g.fillText(line, 0, (i + .5) * step - block.height / 2 + size * .02, max));
                }
                g.restore();
            },
            energies: (energies, shapes, left, y, size) => {
                g.save();
                g.fillStyle = '#fff';
                g.shadowColor = 'rgba(0,0,0,.3)';
                g.shadowBlur = 10;
                energies.forEach((_, i) => { g.beginPath(); g.arc(left + i * (size + 12) + size / 2, y + size / 2, size / 2 + 4, 0, Math.PI * 2); g.fill(); });
                g.restore();
                p.energies(energies, shapes, left, y, size);
            },
            panel: (x, y, side) => {
                g.save();
                g.shadowColor = look.card.shadow[3];
                g.shadowOffsetX = look.card.shadow[0] * 1.6;
                g.shadowOffsetY = look.card.shadow[1] * 1.6;
                g.shadowBlur = look.card.shadow[2] * 2;
                g.fillStyle = '#fff';
                g.beginPath();
                g.roundRect(x, y, side, side, 36);
                g.fill();
                g.restore();
            },
            foot: (value, x, align) => p.text(value, x, height - 44, 700, 24, look.soft, align),
        };
    };
    const missingOf = images => images.filter(image => !image).length;

    // 덱 일람. 위쪽 왼쪽에 제목과 에너지, 오른쪽에 대표 카드, 아래에 카드 20장을 둡니다.
    const list = async (template, names, sources, covers, hero, energies, shapes, title, siteName) => {
        const images = await loadCards(sources, title + siteName + names.join(''));
        const cols = 5, cardW = 272, cardH = cardHeight(cardW), gap = 18, pad = 64, inset = 24, icon = 60, foot = 84, coverW = 280, step = 190;
        const width = pad * 2 + cols * cardW + (cols - 1) * gap, rows = Math.ceil(names.length / cols), gridH = rows * cardH + (rows - 1) * gap;
        const fanW = covers.length ? coverW + step * (covers.length - 1) + 60 : 0, energiesW = energies.length * (icon + 12) - 12;
        const measure = painter(1, 1, '#fff');
        const lines = covers.length ? measure.fit(title, width - pad * 2 - fanW - 40, [100, 88, 76, 64, 54], 3, 900) : measure.fit(title, width - pad * 2 - energiesW - 60, [92, 80, 68, 56, 46], 1, 900);
        const head = covers.length ? 560 : pad + lines.height + 60;
        const p = studio(template, width, head + gridH + inset + foot, { hero: images[covers[0] ?? hero], colors: energies.map(e => vivid[e]), words: title });
        if (covers.length) {
            p.fan(covers.map(n => ({ image: images[n], name: names[n] })), width - pad - fanW / 2, 262, coverW, step, 8);
            const top = 262 - (lines.height + 32 + icon) / 2;
            p.title(lines, pad, top, 'left');
            p.energies(energies, shapes, pad, top + lines.height + 32, icon);
        } else {
            p.title(lines, pad, pad - 8, 'left');
            p.energies(energies, shapes, width - pad - energiesW, pad - 8 + (lines.height - icon) / 2, icon);
        }
        p.board(pad - inset, head - inset, width - pad * 2 + inset * 2, gridH + inset * 2);
        images.forEach((image, i) => p.card(image, names[i], pad + i % cols * (cardW + gap) + cardW / 2, head + Math.floor(i / cols) * (cardH + gap) + cardH / 2, cardW));
        p.foot(siteName, width - pad, 'right');
        return { url: await p.toUrl(), missing: missingOf(images) };
    };

    // 2차원 코드. 대표 카드가 코드 판 뒤에서 올라옵니다. 게임이 읽을 수 있게 코드는 만든 크기 그대로, 여백까지 흰 바탕에 검게 그립니다.
    const code = async (template, qr, names, sources, hero, energies, shapes, title, siteName) => {
        const [image, covers, [heroImage]] = await Promise.all([loadImage(qr), loadCards(sources, title + siteName + names.join('')), loadCards([hero], '')]);
        const width = 1080, pad = 64, icon = 56, side = image.naturalWidth + 24, coverW = 310, rise = 300, foot = 92;
        const lines = title ? painter(1, 1, '#fff').fit(title, width - pad * 2 - 40, [96, 84, 72, 60, 50], 2, 900) : null;
        const energiesY = pad + (lines ? lines.height + 28 : 0), fanY = energiesY + icon + 40, panelY = fanY + (names.length ? rise : 0);
        const p = studio(template, width, panelY + side + foot, { hero: covers[0] ?? heroImage, colors: energies.map(e => vivid[e]), words: title || siteName });
        if (lines) p.title(lines, width / 2, pad, 'center');
        p.energies(energies, shapes, (width - energies.length * (icon + 12) + 12) / 2, energiesY, icon);
        if (names.length) p.fan(covers.map((c, i) => ({ image: c, name: names[i] })), width / 2, fanY + cardHeight(coverW) / 2, coverW, 262, 8);
        p.panel((width - side) / 2, panelY, side);
        p.image(image, (width - image.naturalWidth) / 2, panelY + 12);
        p.foot(siteName, width / 2, 'center');
        return { url: await p.toUrl(), missing: missingOf(covers) };
    };

    // 장식 없는 그림
    const simple = {
        // 덱 일람 그림. covers는 대표 카드가 names에서 몇 번째인지입니다. 대표 카드가 있으면 위쪽 왼쪽에 제목과 덱 에너지, 오른쪽에 대표 카드를 크게 둡니다.
        list: async (names, sources, covers, _, energies, shapes, title, siteName) => {
            const images = await loadCards(sources, title + siteName + names.join(''));
            const cols = 5, cardW = 280, cardH = cardHeight(cardW), gap = 16, pad = 36, foot = 64, coverW = 230, icon = covers.length ? 56 : 48;
            const head = covers.length ? pad * 2 + cardHeight(coverW) : 104;
            const width = pad * 2 + cols * cardW + (cols - 1) * gap;
            const rows = Math.ceil(names.length / cols);
            const p = painter(width, head + rows * cardH + (rows - 1) * gap + foot, '#f5f6f8');

            const coversW = covers.length * (coverW + gap), energiesW = energies.length * (icon + 12) - 12;
            covers.forEach((n, i) => p.card(images[n], names[n], width - pad - coversW + gap + i * (coverW + gap), pad, coverW));
            if (covers.length) {
                const lines = p.fit(title, width - pad * 2 - coversW - 24, [60, 52, 44, 36], 2);
                const top = (head - lines.height - 24 - icon) / 2;
                p.lines(lines, pad, top);
                p.energies(energies, shapes, pad, top + lines.height + 24, icon);
            } else {
                const lines = p.fit(title, width - pad * 2 - energiesW - 24, [40, 34], 1);
                p.lines(lines, pad, (head - lines.height) / 2);
                p.energies(energies, shapes, width - pad - energiesW, (head - icon) / 2, icon);
            }
            images.forEach((image, i) => p.card(image, names[i], pad + i % cols * (cardW + gap), head + Math.floor(i / cols) * (cardH + gap), cardW));
            p.text(siteName, width - pad, p.height - foot / 2, 600, 22, '#626873', 'right');
            return { url: await p.toUrl(), missing: images.filter(image => !image).length };
        },
        // 2차원 코드 그림. 위에서부터 제목, 대표 카드, 코드를 가운데에 놓습니다. 게임이 읽을 수 있게 코드는 만든 크기 그대로 흰 바탕에 그립니다.
        code: async (qr, names, sources, _, energies, shapes, title, siteName) => {
            const [code, images] = await Promise.all([loadImage(qr), loadCards(sources, title + siteName + names.join(''))]);
            const width = 720, pad = 40, gap = 16, coverW = 200, foot = 56;
            const measure = painter(1, 1, '#fff').fit(title, width - pad * 2, [48, 42, 36], 2);
            const titleH = title ? measure.height + 20 : 0, coversH = names.length ? cardHeight(coverW) + 8 : 0;
            const p = painter(width, pad + titleH + coversH + code.naturalHeight + foot, '#fff');
            if (title) p.lines(measure, width / 2, pad, 'center');
            const left = (width - names.length * (coverW + gap) + gap) / 2;
            images.forEach((image, i) => p.card(image, names[i], left + i * (coverW + gap), pad + titleH, coverW));
            p.image(code, (width - code.naturalWidth) / 2, pad + titleH + coversH);
            p.text(siteName, width / 2, p.height - foot / 2, 600, 20, '#626873', 'center');
            return { url: await p.toUrl(), missing: images.filter(image => !image).length };
        },
    };

    window.deckImages = {
        list: (template, ...deck) => template in templates ? list(template, ...deck) : simple.list(...deck),
        code: (template, ...deck) => template in templates ? code(template, ...deck) : simple.code(...deck),
    };
})();
