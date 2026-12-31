// 테라스탈 포켓몬의 테라스탈 연출을 그래픽 카드(WebGL)로 그립니다. 테라스탈 카드의 상세 창을 열 때만 app.js가 받습니다.
// 카드가 살짝 작아지며(app.css의 tera-card) 위쪽에 자리가 생기면, 프리즘 빛이 카드 위로 모여 테라스탈 문양(다섯 갈래의 결정과 가운데 보석)이
// 한 갈래씩 자라납니다. 보석 안에는 카드 타입의 문양(.tera-mark)이 떠오르고, 문양에서부터 수정 결정이 카드를 위에서 아래로 덮어 갑니다.
// 결정이 빛을 모았다가 터지듯 흩어지면 카드에 수정 광택이 남고, 문양은 빛나며 떠 있다가 사라집니다.
// 시간은 CSS 애니메이션(.tera의 mega-clock)을 그대로 따라갑니다. 카드의 크기는 매 장면 화면에서 재어 넘깁니다.
// 뒤쪽(uLayer 0)의 빛은 카드 뒤의 캔버스에 옮겨 놓고, 앞쪽(uLayer 1)의 결정과 문양은 카드 앞의 캔버스에 그립니다.
// 쓸 수 없는 기기(그래픽 가속 없음)에서는 prepare가 false를 돌려주고, app.css의 간단한 연출이 대신 나옵니다.
(() => {
    // 길이의 단위는 카드 너비, 원점은 카드 자리의 가운데, y는 위쪽이 +, 시간은 초입니다.
    const fragment = `
precision highp float;
uniform vec2 uMid; uniform float uUnit, uT, uLayer, uStellar; uniform vec4 uCard; uniform vec3 uTint;
const float EMBLEM = .45, SPREAD = .8, COVERED = 1.65, BURST = 2.05, END = 3.8;
const vec3 WHITE = vec3(1.);

float hash(float n) { return fract(sin(n) * 43758.5453); }
vec2 hash2(vec2 p) { return fract(sin(vec2(dot(p, vec2(127.1, 311.7)), dot(p, vec2(269.5, 183.3)))) * 43758.5453); }
float hash3(vec3 p) { p = fract(p * .3183099 + .1); p *= 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
    vec3 i = floor(x), f = fract(x); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
mat2 turn(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float box(vec2 p, vec2 b, float r) { vec2 q = abs(p) - b + r; return length(max(q, 0.)) + min(max(q.x, q.y), 0.) - r; }
void over(inout vec4 body, vec4 add) { body = vec4(mix(body.rgb, add.rgb, add.a), body.a + add.a * (1. - body.a)); }

vec3 rainbow(float h) { return .55 + .45 * cos(6.2832 * (h + vec3(0., .33, .67))); }
// 결정의 색. 타입 색에 무지개빛이 조금 어리고, 스텔라는 무지개색입니다.
vec3 gem(float h) { return uStellar > .5 ? rainbow(h) : mix(uTint, rainbow(h), .3); }

// 수정의 면(보로노이 칸). x: 칸 경계까지의 거리, y: 칸 번호(0~1), zw: 칸 가운데까지의 벡터
vec4 facets(vec2 x) {
    vec2 n = floor(x), f = fract(x), mg = vec2(0.), mr = vec2(0.);
    float md = 8.;
    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) {
        vec2 g = vec2(float(i), float(j)), r = g + hash2(n + g) - f;
        float d = dot(r, r);
        if (d < md) { md = d; mr = r; mg = g; }
    }
    md = 8.;
    for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) {
        vec2 g = mg + vec2(float(i), float(j)), r = g + hash2(n + g) - f;
        if (dot(mr - r, mr - r) > 1e-5) md = min(md, dot(.5 * (mr + r), normalize(r - mr)));
    }
    return vec4(md, hash(dot(n + mg, vec2(17.31, 71.97))), mr);
}

// 면 하나의 색. 칸 번호로 면의 기울기를 정하고, 돌아가는 빛을 받아 밝아지거나 반짝(spec)입니다.
vec3 shade(float id, float t, out float spec) {
    vec3 n = normalize(vec3(hash(id * 91.7) - .5, hash(id * 57.3 + 3.) - .5, .8));
    vec3 l = normalize(vec3(cos(t * 1.7), .45 + .55 * sin(t * 1.3), 1.1));
    spec = pow(max(dot(reflect(-l, n), vec3(0., 0., 1.)), 0.), 22.);
    return gem(id * .9 + n.x * .6 + t * .08) * (.3 + .7 * max(dot(n, l), 0.));
}

// 삼각형까지의 거리(안쪽이 -)
float tri(vec2 p, vec2 p0, vec2 p1, vec2 p2) {
    vec2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2, v0 = p - p0, v1 = p - p1, v2 = p - p2;
    vec2 q0 = v0 - e0 * clamp(dot(v0, e0) / dot(e0, e0), 0., 1.);
    vec2 q1 = v1 - e1 * clamp(dot(v1, e1) / dot(e1, e1), 0., 1.);
    vec2 q2 = v2 - e2 * clamp(dot(v2, e2) / dot(e2, e2), 0., 1.);
    float s = sign(e0.x * e2.y - e0.y * e2.x);
    vec2 d = min(min(vec2(dot(q0, q0), s * (v0.x * e0.y - v0.y * e0.x)), vec2(dot(q1, q1), s * (v1.x * e1.y - v1.y * e1.x))), vec2(dot(q2, q2), s * (v2.x * e2.y - v2.y * e2.x)));
    return -sqrt(d.x) * sign(d.y);
}

// 네 갈래로 빛나는 반짝임
float star(vec2 d, float s) {
    vec2 a = abs(d) / s;
    return (exp(-a.x * 14.) * exp(-a.y * 1.6) + exp(-a.y * 14.) * exp(-a.x * 1.6)) * .8 + exp(-dot(a, a) * 18.) * 1.4;
}

void main() {
    vec2 p = (gl_FragCoord.xy - uMid) / uUnit;
    float t = uT;
    bool front = uLayer > .5;
    vec2 cc = uCard.xy, hb = uCard.zw, pc = p - cc;
    float dBox = box(pc, hb, hb.x * .05);
    float out_ = 1. - smoothstep(END - .45, END, t);
    float b = t - BURST, e = t - EMBLEM;
    // 문양은 카드 윗변 바로 위(포켓몬의 머리 위)에 섭니다. 가운데 보석에서 다섯 갈래의 결정이 위로 퍼집니다.
    float S0 = hb.x * .48;
    vec2 gemC = cc + vec2(0., hb.y + S0 * .2 + .008 * sin(t * 3.) * step(0., b));
    float charge = smoothstep(SPREAD, BURST, t) * step(t, BURST);
    float pulse = exp(-max(b, 0.) * 4.) * step(0., b);
    vec3 light = vec3(0.); vec4 body = vec4(0.);

    if (!front) {
        // 문양 뒤의 빛과 천천히 도는 빛살
        float r = length(p - gemC), ang = atan(p.y - gemC.y, p.x - gemC.x);
        float on = smoothstep(EMBLEM - .1, EMBLEM + .2, t);
        light += gem(.2) * exp(-r / S0 * 1.5) * on * (.8 + 1.6 * pulse + .6 * charge);
        float rays = pow(noise(vec3(cos(ang + t * .3) * 5., sin(ang + t * .3) * 5., t * .3)), 3.);
        light += gem(ang * .16 + t * .1) * rays * exp(-r / S0 * .55) * on * (1.2 + 2.4 * pulse);
        // 결정에 덮이는 동안 카드 둘레의 빛, 테라스탈한 뒤 남는 타입 색의 빛
        light += gem(.4) * exp(-max(dBox, 0.) * 10.) * (.25 * smoothstep(.2, .6, t) + .9 * charge + .5 * smoothstep(0., .3, b));
    }

    if (front) {
        // 프리즘 빛 알갱이가 소용돌이치며 문양 자리로 모여듭니다.
        if (t < EMBLEM + .3) for (int i = 0; i < 24; i++) {
            float k = float(i), f = fract(hash(k) + t * 1.1);
            float ang = hash(k + 5.) * 6.283 + f * 2.6, R = mix(1.1, .02, f * f);
            vec2 d = p - (gemC + vec2(cos(ang), sin(ang) * .8) * R);
            light += gem(hash(k + 9.)) * .0001 / (dot(d, d) + .00006) * sin(f * 3.1416) * smoothstep(0., .2, t) * (1. - smoothstep(EMBLEM, EMBLEM + .3, t));
        }
        // 문양이 생기는 순간의 섬광
        if (e > 0.) light += (WHITE * 1.6 * exp(-length(p - gemC) / S0 * 2.2) + gem(.3) * exp(-length(p - gemC) / S0 * .9) * .6) * exp(-e * 6.);

        // 수정 결정. 문양에서부터 카드를 위에서 아래로 덮어 가다가 BURST에 터지듯 흩어집니다.
        if (t > SPREAD - .1 && t < BURST && dBox < .03) {
            float level = mix(cc.y + hb.y + .1, cc.y - hb.y - .15, smoothstep(SPREAD, COVERED, t));
            float S1 = hb.x * .18, S2 = hb.x * .46;
            vec4 f = facets(pc / S1), F = facets(pc / S2 + 3.7);
            float sd = dBox - (hash(F.y * 3.) - .5) * .03;
            float grown = (pc.y + F.w * S2) - (level - cc.y) - (hash(F.y * 13.) - .5) * .1;
            float on = smoothstep(0., .04, grown) * (1. - smoothstep(-.006, .006, sd));
            if (on > 0.) {
                float s1, s2;
                vec3 col = shade(F.y + .5, t * .8, s2) * (.85 + dot(F.zw, vec2(hash(F.y * 5.) - .5, hash(F.y * 9.) - .5)) * 1.6);
                col = mix(col, shade(f.y, t, s1), .18);
                float edge = exp(-F.x * 40.) * 1.1 + exp(-f.x * 40.) * .25;
                float born = exp(-grown * 13.);
                over(body, vec4(mix(col, WHITE, .15) * .85, on * mix(.32, .55, charge)));
                light += on * (gem(F.y + t * .2) * edge * .8 + WHITE * (s2 * .6 + s1 * .15) + mix(uTint, WHITE, .5) * born * 1.4 + gem(F.y) * charge * .45);
                light += on * WHITE * exp(-pow(pc.x * .7 + pc.y * .5 - mix(-1.3, 1.3, fract(t * .8)), 2.) * 50.) * .4;
                light += on * mix(uTint, WHITE, .6) * exp(-abs(sd) * 60.) * 1.1;
            }
            // 결정이 번져 가는 경계선
            light += mix(uTint, WHITE, .5) * exp(-abs(p.y - level) * 30.) * (1. - smoothstep(-.01, .01, dBox)) * (1. - smoothstep(COVERED - .1, COVERED + .1, t)) * smoothstep(SPREAD, SPREAD + .1, t) * .9;
        }

        if (b > 0.) {
            // 결정이 터질 때의 섬광과 무지개 충격파
            float r = length(pc / vec2(1., 1.2));
            light += (WHITE * 1.5 * exp(-r * 2.4) + gem(.3) * exp(-r) * .9) * exp(-b * 7.) * smoothstep(0., .02, b);
            float W = 2.3 * (1. - exp(-b * 3.));
            light += exp(-pow((r - W) / (.02 + b * .06), 2.)) * rainbow(r * .8 - b) * exp(-b * 2.2) * 1.4;

            // 흩어지는 수정 조각. 바깥으로 튀어 나가 돌면서 떨어지고, 돌 때마다 면이 번쩍입니다.
            if (b < 1.7) for (int i = 0; i < 36; i++) {
                float k = float(i);
                vec2 o = cc + (vec2(hash(k * 3.1 + .2), hash(k * 7.3 + .5)) - .5) * 1.8 * hb;
                vec2 dir = normalize(o - cc + (vec2(hash(k + 1.), hash(k + 2.)) - .5) * .4);
                float sp = .6 + hash(k + 4.) * 1.5;
                vec2 pos = o + dir * sp * b * (1. - b * .22) + vec2(0., -.85 * b * b);
                float s = hb.x * (.06 + .11 * hash(k + 5.)) * (1. - b * .3);
                vec2 d = p - pos;
                if (dot(d, d) > s * s * 1.7) continue;
                float rot = hash(k + 6.) * 6.283 + b * (hash(k + 7.) - .5) * 16.;
                d = turn(rot) * d / s;
                float ed = tri(d, vec2(0., 1.), vec2(-.85, -.7 + hash(k + 8.) * .4), vec2(.8, -.6));
                float inside = 1. - smoothstep(-.05, .02, ed);
                float flip = .5 + .5 * sin(rot * 2. + k), half_ = step(0., d.x - d.y * .1);
                float fade = 1. - smoothstep(.7, 1.7, b);
                vec3 col = gem(hash(k + 9.) + b * .2);
                over(body, vec4(mix(col, WHITE, .2) * (.5 + .5 * mix(flip, 1. - flip, half_)), inside * .7 * fade));
                light += (mix(col, WHITE, .5) * exp(-abs(ed) * 22.) * 1.1 + WHITE * pow(flip, 10.) * inside * 1.4) * fade;
            }

            // 카드에 남는 수정 광택
            if (dBox < 0.) {
                float a = smoothstep(0., .08, b) * (1. - smoothstep(.8, END - BURST - .1, b));
                vec4 f = facets(pc / (hb.x * .2) + 1.3);
                float s1; vec3 col = shade(f.y, t * 1.4, s1);
                float band = exp(-pow(pc.x * .8 + pc.y * .6 - mix(-1.6, 1.6, smoothstep(.05, 1.1, b)), 2.) * 38.);
                light += ((col * .2 + WHITE * s1 * .28 + gem(f.y) * exp(-f.x * 30.) * .35) * (.35 + band) + WHITE * band * .3) * a;
            }

            // 카드 둘레에서 반짝이는 빛
            for (int i = 0; i < 14; i++) {
                float k = float(i), ph = fract(hash(k + 30.) + b * (.6 + hash(k + 31.) * .5));
                vec2 pos = cc + (vec2(hash(k + 32.), hash(k + 33.)) - .5) * 2. * hb * 1.2;
                light += mix(WHITE, gem(hash(k + 34.)), .4) * star(p - pos, hb.x * .05) * pow(sin(ph * 3.1416), 4.) * smoothstep(.2, .5, b) * .9;
            }
        }

        // 테라스탈 문양. 가운데 보석이 먼저 튀어나오고 결정 다섯 갈래가 차례로 자랍니다. 보석 안의 타입 문양은 .tera-mark(HTML)입니다.
        if (e > 0.) {
            float sc = smoothstep(0., .18, e) * (1. + .2 * exp(-e * 6.) * sin(e * 22.));
            float S = S0 * sc;
            vec2 d = p - gemC;
            if (S > 1e-3 && length(d) < S0 * 1.6) {
                float best = 0., id = 0., sdist = 1.;
                // 바깥 결정부터 그려 가운데 결정이 맨 위에 옵니다.
                for (int i = 0; i < 5; i++) {
                    float k = float(i < 2 ? i - 2 : (i < 4 ? i - 1 : 0));
                    float grow = smoothstep(.08 + abs(k) * .07, .3 + abs(k) * .07, e);
                    float ang = k * .5, L = S * (1. - abs(k) * .17) * grow, w = S * (.2 - abs(k) * .02), m = L * .32;
                    if (L < 1e-3) continue;
                    vec2 u = vec2(dot(d, vec2(cos(ang), -sin(ang))), dot(d, vec2(sin(ang), cos(ang))) - S * .12);
                    float hw = u.y < m ? w * (.3 + .7 * u.y / m) : w * (L - u.y) / (L - m);
                    float ed = max(abs(u.x) - hw, max(-u.y, u.y - L));
                    if (ed < .003) { best = 1. - smoothstep(-.003, .003, ed); id = k * 4. + step(0., u.x) + 2. * step(m, u.y); sdist = ed; }
                }
                // 가운데 육각 보석. 안쪽을 어둡게 두어 타입 문양이 잘 보이게 합니다.
                float hex = max(abs(d.x) * .866 + abs(d.y) * .5, abs(d.y)) - S * .3;
                if (hex < .003) { best = 1. - smoothstep(-.003, .003, hex); id = 30. + floor((atan(d.y, d.x) + 3.1416) / 1.0472); sdist = hex; }
                if (best > 0.) {
                    float s1; vec3 col = shade(fract(id * .137 + .3), t * .9, s1);
                    float core = id >= 30. ? .55 : 1.15;
                    float glint = exp(-pow(d.x * .7 + d.y * .4 - mix(-S * 1.6, S * 1.6, fract(e * .7)), 2.) / (S * S) * 40.);
                    float rim = exp(-abs(sdist) / S * 22.);
                    over(body, vec4(mix(col * core, col * .3, rim * .7), best * out_));
                    light += best * out_ * (WHITE * (s1 * .8 + glint * 1.1) + mix(uTint, WHITE, .7) * exp(-abs(sdist) / S * 70.) * (1.1 + pulse) + gem(id * .1) * (.25 + .6 * pulse + .4 * charge));
                }
            }
            // 갈래가 다 자랄 때 결정 끝에서 터지는 반짝임
            for (int i = 0; i < 5; i++) {
                float k = float(i) - 2., ang = k * .5, L = S0 * (1. - abs(k) * .17);
                vec2 tip = vec2(sin(ang), cos(ang)) * L + vec2(0., S0 * .12);
                float c = e - .3 - abs(k) * .07;
                light += WHITE * star(p - gemC - tip, hb.x * .07) * exp(-max(c, 0.) * 5.) * smoothstep(-.05, 0., c) * out_;
            }
        }
    }

    light *= out_;
    vec3 col = 1. - exp(-light * 1.2);
    col += (hash3(vec3(gl_FragCoord.xy, t)) - .5) / 160. * step(.004, max(col.r, max(col.g, col.b)));
    col = clamp(col, 0., 1.);
    float glow = max(col.r, max(col.g, col.b));
    gl_FragColor = vec4(col + body.rgb * body.a * (1. - glow), max(glow, glow + body.a * (1. - glow)));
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
            console.warn('테라스탈 연출을 준비하지 못했습니다.', gl.getAttachedShaders(program).map(s => gl.getShaderInfoLog(s)).join('\n'));
            return false;
        }
        gl.useProgram(program);
        gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
        gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
        const corner = gl.getAttribLocation(program, 'a');
        gl.enableVertexAttribArray(corner);
        gl.vertexAttribPointer(corner, 2, gl.FLOAT, false, 0, 0);
        for (const name of ['uMid', 'uUnit', 'uT', 'uLayer', 'uCard', 'uTint', 'uStellar']) at[name] = gl.getUniformLocation(program, name);
        return true;
    };

    // "#3d8bff" -> [0.24, 0.55, 1]
    const rgb = hex => [1, 3, 5].map(i => parseInt(hex.slice(i, i + 2), 16) / 255);

    // art: CardArt의 바깥 요소. 연출이 끝나거나 창이 닫히면 끝나는 Promise를 돌려줍니다.
    const play = (art, clock) => new Promise(done => {
        const stage = art.closest('.card-stage').getBoundingClientRect(), box = art.getBoundingClientRect();
        const card = art.querySelector('.tera-card'), mark = art.querySelector('.tera-mark');
        // 왼쪽 칸 전체를 덮되, 긴 상세 창에서는 카드 아래로 반 장까지만 그립니다.
        const width = stage.width, height = Math.min(stage.height, box.bottom - stage.top + box.height / 2);
        const place = `left:${stage.left - box.left}px;top:${stage.top - box.top}px;width:${width}px;height:${height}px`;
        canvas.style.cssText = back.style.cssText = place;
        const stellar = art.dataset.tera === 'stellar';
        gl.uniform3fv(at.uTint, stellar ? [.62, .9, 1] : rgb(/^#[0-9a-f]{6}$/i.test(art.dataset.tera ?? '') ? art.dataset.tera : '#9fe4ff'));
        gl.uniform1f(at.uStellar, stellar ? 1 : 0);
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
        art.querySelector('.tera-back').prepend(back);
        art.querySelector('.tera').prepend(canvas);
        const frame = now => {
            if (!art.isConnected || clock.playState === 'finished' || clock.playState === 'idle' || gl.isContextLost()) {
                canvas.remove();
                back.remove();
                return done();
            }
            if (last) slow = slow * .9 + Math.min(now - last, 60) * .1;
            last = now;
            if (slow > 24 && scale > .6) { scale *= .75; slow = 0; last = 0; resize(); }
            // 작아지는 카드의 지금 위치와 크기(카드 너비 단위, 위쪽이 +)
            const r = card.getBoundingClientRect();
            gl.uniform4f(at.uCard, (r.left + r.width / 2 - box.left - box.width / 2) / box.width, -(r.top + r.height / 2 - box.top - box.height / 2) / box.width,
                r.width / 2 / box.width, r.height / 2 / box.width);
            // 타입 문양을 셰이더의 가운데 보석(gemC) 자리에 맞춥니다. S0 = 카드 너비의 0.24배
            if (mark) {
                const s0 = r.width * .24, size = s0 * .4;
                mark.style.cssText = `left:${r.left + r.width / 2 - box.left - size / 2}px;top:${r.top - box.top - s0 * .2 - size / 2}px;width:${size}px`;
            }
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

    window.terastal = { prepare: () => ready ??= setup(), play };
})();
