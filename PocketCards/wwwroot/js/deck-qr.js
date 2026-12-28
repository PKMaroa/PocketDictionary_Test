// 이미지에서 덱 2차원 코드(QR)를 읽습니다. 불러오기 창을 쓸 때만 app.js의 watchQr가 jsQR과 함께 받습니다.
// 게임 화면의 코드는 칸이 점으로 떨어져 있고 색이 옅어지며 가운데에 그림이 있어 jsQR만으로는 읽지 못합니다.
// 그래서 세 모서리의 사각형으로 칸의 위치를 구하고, 칸마다 점이 있는지 봐서 네모 칸의 코드로 다시 그린 뒤 jsQR에 넘깁니다.
(() => {
    // 주변 평균보다 어두운 점을 1로 둡니다. 배경색이나 코드 색이 서서히 바뀌어도 나뉩니다.
    const binarize = ({ data, width, height }) => {
        const gray = new Float32Array(width * height), dark = new Uint8Array(width * height);
        const sums = new Float64Array((width + 1) * (height + 1)), stride = width + 1;
        for (let y = 0; y < height; y++) {
            let row = 0;
            for (let x = 0; x < width; x++) {
                const i = y * width + x, p = i * 4;
                row += gray[i] = data[p] * .3 + data[p + 1] * .59 + data[p + 2] * .11;
                sums[(y + 1) * stride + x + 1] = sums[y * stride + x + 1] + row;
            }
        }
        const reach = Math.max(12, Math.round(Math.max(width, height) / 16));
        for (let y = 0; y < height; y++) {
            const top = Math.max(0, y - reach), bottom = Math.min(height, y + reach + 1);
            for (let x = 0; x < width; x++) {
                const left = Math.max(0, x - reach), right = Math.min(width, x + reach + 1);
                const mean = (sums[bottom * stride + right] - sums[top * stride + right] - sums[bottom * stride + left] + sums[top * stride + left]) / ((bottom - top) * (right - left));
                if (gray[y * width + x] < mean - 8) dark[y * width + x] = 1;
            }
        }
        return { dark, width, height };
    };

    // 가로나 세로로 훑을 때 어두움·밝음이 1:1:3:1:1인지. 맞으면 한 칸의 크기, 아니면 0입니다.
    const moduleOf = runs => {
        const size = (runs[0] + runs[1] + runs[2] + runs[3] + runs[4]) / 7;
        return size >= 1.5 && Math.abs(runs[2] - size * 3) < size * 1.2 && [0, 1, 3, 4].every(i => Math.abs(runs[i] - size) < size * .7) ? size : 0;
    };

    // 세 모서리에 있는 사각형의 중심과 한 칸의 크기를 찾습니다.
    const findCorners = ({ dark, width, height }) => {
        const found = [];
        // (x, y)에서 위아래로 뻗어 세로 방향도 같은 모양인지 확인합니다.
        const vertical = (x, y) => {
            const runs = [0, 0, 0, 0, 0], at = v => dark[v * width + x];
            let up = y, down = y + 1;
            for (let k = 2; k >= 0; k--) while (up >= 0 && at(up) === (k + 1) % 2) { runs[k]++; up--; }
            const middle = runs[2];
            for (let k = 2; k <= 4; k++) while (down < height && at(down) === (k + 1) % 2) { runs[k]++; down++; }
            return { size: moduleOf(runs), y: y + (runs[2] - middle * 2) / 2 + 1 };
        };
        for (let y = 0; y < height; y++) {
            const runs = [];
            for (let x = 0, start = 0; x <= width; x++) {
                if (x < width && dark[y * width + x] === dark[y * width + start]) continue;
                runs.push(x - start);
                if (runs.length > 5) runs.shift();
                // 방금 끝난 줄이 어두우면 어두움·밝음·어두움·밝음·어두움입니다.
                if (runs.length === 5 && dark[y * width + start]) {
                    const across = moduleOf(runs), center = x - runs[4] - runs[3] - runs[2] / 2;
                    const down = across ? vertical(Math.floor(center), y) : null;
                    if (down?.size && Math.abs(down.size - across) < across * .4) {
                        const size = (across + down.size) / 2;
                        const near = found.find(f => Math.hypot(f.x - center, f.y - down.y) < size * 2);
                        if (near) {
                            near.x += (center - near.x) / ++near.count;
                            near.y += (down.y - near.y) / near.count;
                            near.size += (size - near.size) / near.count;
                        } else found.push({ x: center, y: down.y, size, count: 1 });
                    }
                }
                start = x;
            }
        }
        return found.filter(f => f.count > 1).sort((a, b) => b.count - a.count).slice(0, 10);
    };

    // 크기가 비슷하고 직각이등변삼각형을 이루는 세 개를, 그럴듯한 순서로 돌려줍니다.
    const findTriples = corners => {
        const triples = [];
        for (const a of corners) for (const b of corners) for (const c of corners) {
            if (a === b || b === c || a === c) continue;
            const right = [b.x - a.x, b.y - a.y], down = [c.x - a.x, c.y - a.y];
            const w = Math.hypot(...right), h = Math.hypot(...down);
            if (right[0] * down[1] - right[1] * down[0] <= 0) continue;
            const skew = Math.abs(right[0] * down[0] + right[1] * down[1]) / (w * h), ratio = Math.abs(w - h) / Math.max(w, h);
            const sizes = [a.size, b.size, c.size], spread = Math.max(...sizes) / Math.min(...sizes) - 1;
            if (skew > .15 || ratio > .15 || spread > .4) continue;
            // 기울어진 코드는 가로로 잰 칸이 실제보다 길게 나옵니다.
            const tilt = Math.atan2(right[1], right[0]), size = (a.size + b.size + c.size) / 3 * Math.max(Math.abs(Math.cos(tilt)), Math.abs(Math.sin(tilt)));
            triples.push({ a, right, down, score: skew + ratio + spread, version: ((w + h) / 2 / size + 7 - 17) / 4 });
        }
        return triples.sort((x, y) => x.score - y.score).slice(0, 6);
    };

    // 칸마다 가운데 다섯 곳을 봐서 점이 있는지 정합니다. 버전이 틀리면 규칙적으로 번갈아 나와야 할 줄이 어긋나므로 null입니다.
    const sample = ({ dark, width, height }, { a, right, down }, dimension) => {
        const span = dimension - 7, cells = [];
        const at = (column, row) => {
            const u = (column - 3.5) / span, v = (row - 3.5) / span;
            const x = Math.floor(a.x + right[0] * u + down[0] * v), y = Math.floor(a.y + right[1] * u + down[1] * v);
            return x >= 0 && y >= 0 && x < width && y < height ? dark[y * width + x] : 0;
        };
        for (let row = 0; row < dimension; row++) for (let column = 0; column < dimension; column++) {
            const x = column + .5, y = row + .5, d = .18;
            cells.push(at(x, y) + at(x - d, y) + at(x + d, y) + at(x, y - d) + at(x, y + d) >= 3 ? 1 : 0);
        }
        let matched = 0;
        for (let i = 8; i < dimension - 8; i++) matched += (cells[6 * dimension + i] === (i + 1) % 2) + (cells[i * dimension + 6] === (i + 1) % 2);
        return matched / (2 * (dimension - 16)) > .75 ? cells : null;
    };

    const decodeCells = (cells, dimension) => {
        const scale = 4, quiet = 4, side = (dimension + quiet * 2) * scale, pixels = new Uint8ClampedArray(side * side * 4).fill(255);
        for (let y = 0; y < dimension * scale; y++) for (let x = 0; x < dimension * scale; x++) {
            if (!cells[Math.floor(y / scale) * dimension + Math.floor(x / scale)]) continue;
            const p = ((y + quiet * scale) * side + x + quiet * scale) * 4;
            pixels[p] = pixels[p + 1] = pixels[p + 2] = 0;
        }
        return jsQR(pixels, side, side, { inversionAttempts: 'dontInvert' })?.data;
    };

    const readDots = pixels => {
        const image = binarize(pixels);
        for (const triple of findTriples(findCorners(image))) {
            const versions = [...Array(20).keys()].map(i => i + 1).filter(v => Math.abs(v - triple.version) < 2.5)
                .sort((x, y) => Math.abs(x - triple.version) - Math.abs(y - triple.version));
            for (const version of versions) {
                const dimension = 17 + version * 4, cells = sample(image, triple, dimension);
                const text = cells && decodeCells(cells, dimension);
                if (text) return text;
            }
        }
        return null;
    };

    // 큰 사진과 작은 캡처를 모두 읽도록 크기를 바꿔 가며 찾습니다. 코드에 딱 맞게 자른 그림도 읽도록 둘레에 흰 여백을 둡니다.
    window.readDeckQr = image => {
        const { naturalWidth: w, naturalHeight: h } = image, longest = Math.max(w, h);
        for (const side of new Set([1400, 900, 2200, 600].map(s => Math.min(s, longest * 3)))) {
            const scale = side / longest, margin = Math.round(side * .06), canvas = document.createElement('canvas');
            canvas.width = Math.round(w * scale) + margin * 2;
            canvas.height = Math.round(h * scale) + margin * 2;
            const g = canvas.getContext('2d', { willReadFrequently: true });
            g.fillStyle = '#fff';
            g.fillRect(0, 0, canvas.width, canvas.height);
            g.imageSmoothingQuality = 'high';
            g.drawImage(image, margin, margin, canvas.width - margin * 2, canvas.height - margin * 2);
            const pixels = g.getImageData(0, 0, canvas.width, canvas.height);
            const text = readDots(pixels) || jsQR(pixels.data, pixels.width, pixels.height)?.data;
            if (text) return text;
        }
        return null;
    };
})();
