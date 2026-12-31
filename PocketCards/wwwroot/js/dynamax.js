// 포켓몬 VMAX의 다이맥스 연출을 그래픽 카드(WebGL)로 그립니다. VMAX 카드의 상세 창을 열 때만 app.js가 받습니다.
// 카드가 붉은 기운 속에서 세 번에 걸쳐 커지고(크기는 app.css의 dmax-grow), 다 커지면 섬광이 터진 뒤 붉은 구름 3개가 카드 위쪽을 맴돕니다.
// 시간은 CSS 애니메이션(.dmax의 mega-clock)을 그대로 따라갑니다. 커지는 카드의 위치와 크기는 매 장면 화면에서 재어 넘깁니다.
// 구름이 카드 뒤로 돌아가는 모습을 위해 한 장면을 두 번 그립니다. 뒤쪽(uLayer 0)은 카드 뒤의 캔버스에 옮겨 놓고, 앞쪽(uLayer 1)은 카드 앞의 캔버스에 그립니다.
// 쓸 수 없는 기기(그래픽 가속 없음)에서는 prepare가 false를 돌려주고, app.css의 간단한 연출이 대신 나옵니다.
(() => {
    // 길이의 단위는 카드 너비, 원점은 카드 자리의 가운데, y는 위쪽이 +, 시간은 초입니다.
    const fragment = `
precision highp float;
uniform vec2 uMid; uniform float uUnit, uT, uLayer; uniform vec4 uCard;
const float FULL = 1.6, CLOUD = 1.8, END = 3.6;
const vec3 RED = vec3(1., .07, .06), DEEP = vec3(.5, 0., .05), PINK = vec3(1., .28, .5), HOT = vec3(1., .82, .74);

float hash(float n) { return fract(sin(n) * 43758.5453); }
float hash3(vec3 p) { p = fract(p * .3183099 + .1); p *= 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
    vec3 i = floor(x), f = fract(x); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm(vec3 p) { return noise(p) * .54 + noise(p * 2.03 + 7.) * .28 + noise(p * 4.1 + 3.) * .18; }
mat2 turn(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float box(vec2 p, vec2 b, float r) { vec2 q = abs(p) - b + r; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - r; }
float spark(vec2 p, vec2 a, vec2 b, float w) { vec2 d = b - a; float k = clamp(dot(p - a, d) / max(dot(d, d), 1e-5), 0., 1.); float r = length(p - a - d * k); return w * w / (r * r + w * w * .35) * (.25 + .75 * k); }

// a에서 b로 뻗는 지그재그 번개. seed가 바뀌면 모양이 바뀝니다.
float bolt(vec2 p, vec2 a, vec2 b, float seed) {
    vec2 d = b - a; float L = length(d); vec2 u = d / L;
    float s = dot(p - a, u) / L;
    if (s < 0. || s > 1.) return 0.;
    float off = ((noise(vec3(s * 5., seed, 0.)) - .5) * .34 + (noise(vec3(s * 17., seed, 4.)) - .5) * .1) * L * sin(s * 3.1416);
    float w = abs(dot(p - a, vec2(-u.y, u.x)) - off);
    return (exp(-w * w * 60000.) * 1.6 + exp(-w * 70.) * .35) * (1. - s * .6);
}

// 붉은 구름 하나. 둥근 덩어리 다섯을 겹친 뭉게구름 모양에 노이즈로 몽실몽실한 가장자리를 줍니다.
// 덩어리 안의 주름은 깊은 곳이 검붉고 솟은 곳이 붉게 빛나며, 가는 줄무늬가 주홍빛으로 달아올라 꿈틀거립니다.
void cloud(vec2 p, vec2 c, float s, float seed, float a, float cover, inout vec3 light, inout vec4 body) {
    vec2 q = (p - c) / s;
    if (dot(q, q) > 6.) return;
    float t = uT;
    float f = .46 - length((q - vec2(-.55, -.08)) / vec2(1., .78));
    f = max(f, .58 - length((q - vec2(0., .02)) / vec2(1., .85)));
    f = max(f, .44 - length((q - vec2(.56, -.06)) / vec2(1., .76)));
    f = max(f, .36 - length(q - vec2(-.24, .3)));
    f = max(f, .34 - length(q - vec2(.27, .29)));
    f += (fbm(vec3(q * turn(t * .9 + seed) * 3., t * .8 + seed)) - .5) * .32;
    float dens = smoothstep(0., .06, f) * a;
    float billow = smoothstep(.38, .68, fbm(vec3(q * 4.2 + vec2(t * .5, -t * .3), seed + 5.)));
    float ridge = 1. - abs(fbm(vec3(q * 3.4 + vec2(t * .7, -t * .4), seed + t * .6)) * 2. - 1.);
    float heat = pow(ridge, 8.) * smoothstep(.03, .3, f);
    float flick = .7 + .7 * step(.86, hash(floor(t * 14.) + seed * 7.));
    float rim = smoothstep(-.01, .02, f) * (1. - smoothstep(.02, .12, f));
    vec3 col = mix(mix(vec3(.72, .05, .05), vec3(.2, .0, .02), billow * .9), vec3(.26, .0, .03), smoothstep(0., .45, f) * .4);
    body = vec4(col, dens * cover);
    light += a * (RED * rim * 1.3 + mix(RED, vec3(1., .45, .18), heat) * heat * 2.2 * flick + RED * exp(-max(0., -f) * 9.) * .35 + RED * dens * .18 * (1. - billow));
}
void main() {
    vec2 p = (gl_FragCoord.xy - uMid) / uUnit;
    float t = uT;
    bool front = uLayer > .5;
    vec2 cc = uCard.xy, hb = uCard.zw, pc = p - cc;
    float dBox = box(pc, hb, hb.x * .05), baseY = cc.y - hb.y;
    float out_ = 1. - smoothstep(END - .45, END, t);
    float growing = smoothstep(.1, .35, t) * (1. - smoothstep(FULL + .1, FULL + .7, t));
    vec3 light = vec3(0.); vec4 body = vec4(0.);

    if (!front) {
        // 카드를 둘러싸고 위로 피어오르는 붉은 기운
        float lick = fbm(vec3(p.x * 3.6, p.y * 2.4 - t * 3.6, t * .7));
        float aura = exp(-max(dBox, 0.) * mix(16., 4.5, lick * lick)) * (growing * 1.2 + .35 * smoothstep(.1, .4, t));
        light += mix(DEEP, RED, lick) * aura * 1.4;
        // 아래에서 솟구치는 에너지 기둥
        float head = mix(-1.8, cc.y + hb.y + .3, smoothstep(0., .45, t));
        float col = exp(-pow(pc.x / max(hb.x * 1.1, .12), 2.) * 1.6) * smoothstep(head + .25, head - .2, p.y) * growing;
        float streak = pow(noise(vec3(p.x * 26., p.y * 1.6 - t * 9., 2.)), 3.);
        light += (DEEP * .6 + RED * streak * 1.4) * col;
        // 바닥의 붉은 빛
        light += RED * exp(-length(vec2(pc.x / 1.1, (p.y - baseY) / .09))) * .5 * smoothstep(.1, .5, t);
    }

    // 커질 때마다 바닥에 퍼지는 충격파. 바닥보다 아래(앞쪽) 절반은 카드 앞에 그립니다.
    for (int i = 0; i < 3; i++) {
        float a = t - (.6 + float(i) * .5);
        if (a > 0. && a < 1.) {
            float R = .25 + a * (1.3 + float(i) * .4);
            float ring = exp(-pow((length(vec2(pc.x, (p.y - baseY) * 3.6)) - R) / (.025 + a * .05), 2.)) * exp(-a * 3.2) * (1. + float(i) * .4);
            float near = step(p.y, baseY);
            light += mix(RED, HOT, .25) * ring * (front ? near : 1. - near) * 1.3;
        }
    }

    if (front) {
        // 커지는 동안 카드 가장자리에서 튀는 붉은 번개
        if (growing > 0.) for (int i = 0; i < 7; i++) {
            float k = float(i), seed = k * 13. + floor(t * 9. + hash(k) * 3.) * 7.1;
            float ang = hash(seed) * 6.283; vec2 dir = vec2(cos(ang), sin(ang));
            float m = min(hb.x / max(abs(dir.x), 1e-3), hb.y / max(abs(dir.y), 1e-3));
            light += mix(RED, HOT, .55) * bolt(p, cc + dir * m * .9, cc + dir * (m + .12 + .2 * hash(seed + 1.)) + vec2(0., .05), seed) * growing * step(.35, hash(seed + 2.));
        }
        // 커질 때마다 카드가 붉게 번쩍입니다.
        for (int i = 0; i < 3; i++) {
            float a = t - (.6 + float(i) * .5);
            if (a > -.05 && a < .6) light += mix(RED, HOT, .4) * exp(-max(dBox, 0.) * 12.) * exp(-max(a, 0.) * 7.) * smoothstep(-.05, 0., a) * .9;
        }
        // 위로 솟는 불티
        if (t < FULL + .8) for (int i = 0; i < 28; i++) {
            float k = float(i), f = fract(hash(k) + t * (.45 + hash(k + 40.) * .5));
            float x = cc.x + (hash(k + 9.) - .5) * hb.x * 2.8, y = mix(baseY - .2, cc.y + hb.y + .5, f);
            light += mix(RED, PINK, hash(k + 3.)) * spark(p, vec2(x, y - .05), vec2(x, y), .004) * sin(f * 3.1416) * growing * 1.2;
        }
        // 다 커졌을 때의 섬광, 빛살, 충격파
        float b = t - FULL;
        if (b > 0.) {
            float r = length(pc), ang = atan(pc.y, pc.x);
            light += (HOT * 2.8 * exp(-r * 2.4) + RED * exp(-r * .9) * 1.1) * exp(-b * 4.2) * smoothstep(0., .03, b);
            light += mix(RED, HOT, .4) * pow(noise(vec3(cos(ang) * 8., sin(ang) * 8., b * 1.2)), 4.) * 4. * exp(-r * 1.3) * exp(-b * 3.4);
            float W = 1.9 * (1. - exp(-b * 2.8));
            light += exp(-pow((r - W) / (.02 + b * .05), 2.)) * mix(RED, HOT, .3) * exp(-b * 2.4) * 1.6;
        }
    }

    // 카드 위쪽을 맴도는 붉은 구름 3개. 타원의 앞쪽 절반을 지날 때는 카드 앞에, 뒤쪽 절반은 카드 뒤에 그립니다.
    float ca = smoothstep(CLOUD, CLOUD + .5, t) * out_;
    if (ca > 0.) {
        vec2 o = cc + vec2(0., hb.y * .5), orbit = vec2(hb.x * 1.15, hb.x * .26);
        for (int i = 0; i < 3; i++) {
            float th = t * 2.8 + float(i) * 2.0944 + .6, near = -sin(th);
            float side = smoothstep(-.18, .18, near), weight = front ? side : 1. - side;
            if (weight > 0.) {
                vec3 l = vec3(0.); vec4 bo = vec4(0.);
                cloud(p, o + vec2(cos(th), sin(th)) * orbit, hb.x * .52 * (1. + .16 * near) * mix(.35, 1., ca), float(i) * 5.3, ca, front ? .85 : .95, l, bo);
                light += l * weight * mix(.8, 1., near * .5 + .5);
                bo.a *= weight;
                body = vec4(mix(body.rgb, bo.rgb, bo.a), body.a + bo.a * (1. - body.a));
            }
        }
        // 구름에서 떨어지는 붉은 불씨
        if (front) for (int i = 0; i < 18; i++) {
            float k = float(i), f = fract(hash(k + 70.) + t * .55), th = hash(k + 71.) * 6.283;
            vec2 d = p - (o + vec2(cos(th), sin(th)) * orbit + vec2((hash(k + 72.) - .5) * .2, -f * .7));
            light += mix(RED, PINK, hash(k + 73.)) * .0001 / (dot(d, d) + .00006) * sin(f * 3.1416) * ca * .5;
        }
    }

    light *= out_;
    vec3 c = 1. - exp(-light * 1.25);
    c += (hash3(vec3(gl_FragCoord.xy, t)) - .5) / 160. * step(.004, max(c.r, max(c.g, c.b)));
    c = clamp(c, 0., 1.);
    float glow = max(c.r, max(c.g, c.b));
    gl_FragColor = vec4(c + body.rgb * body.a * (1. - glow), max(glow, glow + body.a * (1. - glow)));
}`;
    let canvas, back, pen, gl, at = {}, ready;

    const setup = () => {
        canvas = document.createElement('canvas');
        back = document.createElement('canvas');
        pen = back.getContext('2d');
        canvas.addEventListener('webglcontextlost', () => { ready = undefined; });
        gl = canvas.getContext('webgl', { premultipliedAlpha: true, antialias: false, depth: false, failIfMajorPerformanceCaveat: true, powerPreference: 'high-performance' });
        if (!gl || !pen) return false;
        const program = gl.createProgram();
        for (const [type, source] of [[gl.VERTEX_SHADER, 'attribute vec2 a; void main() { gl_Position = vec4(a, 0., 1.); }'], [gl.FRAGMENT_SHADER, fragment]]) {
            const shader = gl.createShader(type);
            gl.shaderSource(shader, source);
            gl.compileShader(shader);
            gl.attachShader(program, shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
            console.warn('다이맥스 연출을 준비하지 못했습니다.', gl.getAttachedShaders(program).map(s => gl.getShaderInfoLog(s)).join('\n'));
            return false;
        }
        gl.useProgram(program);
        gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
        gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
        const corner = gl.getAttribLocation(program, 'a');
        gl.enableVertexAttribArray(corner);
        gl.vertexAttribPointer(corner, 2, gl.FLOAT, false, 0, 0);
        for (const name of ['uMid', 'uUnit', 'uT', 'uLayer', 'uCard']) at[name] = gl.getUniformLocation(program, name);
        return true;
    };

    // art: CardArt의 바깥 요소. 연출이 끝나거나 창이 닫히면 끝나는 Promise를 돌려줍니다.
    const play = (art, clock) => new Promise(done => {
        const stage = art.closest('.card-stage').getBoundingClientRect(), box = art.getBoundingClientRect(), card = art.querySelector('.dmax-card');
        // 왼쪽 칸 전체를 덮되, 긴 상세 창에서는 카드 아래로 반 장까지만 그립니다.
        const width = stage.width, height = Math.min(stage.height, box.bottom - stage.top + box.height / 2);
        const place = `left:${stage.left - box.left}px;top:${stage.top - box.top}px;width:${width}px;height:${height}px`;
        canvas.style.cssText = back.style.cssText = place;
        // 한 장면을 두 번 그리므로 약 50만 점까지만 그리고, 느리면 더 줄입니다.
        let scale = Math.min(devicePixelRatio || 1, 2, Math.sqrt(5e5 / (width * height))), last = 0, slow = 0;
        const resize = () => {
            back.width = canvas.width = Math.round(width * scale);
            back.height = canvas.height = Math.round(height * scale);
            gl.viewport(0, 0, canvas.width, canvas.height);
            gl.uniform2f(at.uMid, (box.left + box.width / 2 - stage.left) * scale, canvas.height - (box.top + box.height / 2 - stage.top) * scale);
            gl.uniform1f(at.uUnit, box.width * scale);
        };
        resize();
        art.querySelector('.dmax-back').prepend(back);
        art.querySelector('.dmax').prepend(canvas);
        const frame = now => {
            if (!art.isConnected || clock.playState === 'finished' || clock.playState === 'idle' || gl.isContextLost()) {
                canvas.remove();
                back.remove();
                return done();
            }
            if (last) slow = slow * .9 + Math.min(now - last, 60) * .1;
            last = now;
            if (slow > 24 && scale > .6) { scale *= .75; slow = 0; last = 0; resize(); }
            // 커지는 카드의 지금 위치와 크기(카드 너비 단위, 위쪽이 +)
            const r = card.getBoundingClientRect();
            gl.uniform4f(at.uCard, (r.left + r.width / 2 - box.left - box.width / 2) / box.width, -(r.top + r.height / 2 - box.top - box.height / 2) / box.width,
                r.width / 2 / box.width, r.height / 2 / box.width);
            gl.uniform1f(at.uT, (clock.currentTime ?? 0) / 1000);
            gl.uniform1f(at.uLayer, 0);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            pen.clearRect(0, 0, back.width, back.height);
            pen.drawImage(canvas, 0, 0);
            gl.uniform1f(at.uLayer, 1);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            requestAnimationFrame(frame);
        };
        requestAnimationFrame(frame);
    });

    window.dynamax = { prepare: () => ready ??= setup(), play };
})();
