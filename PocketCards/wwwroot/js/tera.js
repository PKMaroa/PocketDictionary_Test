// 테라스탈 포켓몬의 테라스탈 연출을 그래픽 카드(WebGL)로 그립니다. 테라스탈 카드의 상세 창을 열 때만 app.js가 받습니다.
// 1. 카드 자리의 바닥에서 수정 바위(끝이 뾰족한 육각기둥 9개)가 차례로 솟아오르고, 다 솟으면 금이 빛나며 떨립니다.
// 2. 바위가 깨지면서 조각이 튀고, 바위 모양의 수정 잔상이 두 겹으로 퍼져 나갑니다.
// 3. 카드가 나타나고(app.css의 tera-card) 머리 위에 타입별 테라스탈 문양(.tera-mark, TeraJewel.razor)이 달립니다. 문양은 HTML(SVG)이고 이 셰이더는 그 둘레의 빛을 그립니다.
// 시간은 CSS 애니메이션(.tera의 mega-clock)을 그대로 따라갑니다. 카드의 크기는 매 장면 화면에서 재어 넘깁니다.
// 뒤쪽(uLayer 0)의 빛은 카드 뒤의 캔버스에 옮겨 놓고, 앞쪽(uLayer 1)의 결정과 문양은 카드 앞의 캔버스에 그립니다.
// 쓸 수 없는 기기(그래픽 가속 없음)에서는 prepare가 false를 돌려주고, app.css의 간단한 연출이 대신 나옵니다.
(() => {
    // 길이의 단위는 카드 너비, 원점은 카드 자리의 가운데, y는 위쪽이 +, 시간은 초입니다.
    const fragment = `
precision highp float;
uniform vec2 uMid; uniform float uUnit, uT, uLayer, uStellar; uniform vec4 uCard; uniform vec3 uTint;
// RISE: 수정 바위가 솟기 시작, RISEN: 다 솟음, BURST: 바위가 깨지고 카드가 나타남, EMBLEM: 문양이 달림
const float RISE = .12, RISEN = 1.05, BURST = 1.6, EMBLEM = 1.72, END = 3.8;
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

// 수정 바위를 이루는 기둥 하나(k: 0~8, 가운데가 4). 끝이 뾰족한 육각기둥이 바닥(y0) 밑에서 차례로 솟아오르고, 바깥 기둥일수록 짧고 바깥으로 기웁니다.
// 돌려주는 값은 기둥까지의 거리(안쪽이 -). lu: 기둥 안의 좌표(x는 그 높이의 반폭으로 나눈 값, y는 뾰족한 끝이 시작되는 곳부터 반폭 단위)
float pillar(vec2 p, float k, vec2 cc, vec2 hb, float y0, float t, out vec2 lu) {
    float n = k / 8. - .5;
    float r = clamp((t - RISE - abs(n) * .5 - hash(k + 5.) * .12) / .45, 0., 1.);
    if (r <= 0.) { lu = vec2(0.); return 1.; }
    float m = r - 1.;
    r = 1. + 2.7 * m * m * m + 1.7 * m * m; // 살짝 더 솟았다가 내려앉습니다.
    float x = cc.x + n * hb.x * 2.3 + (hash(k + 1.) - .5) * hb.x * .12;
    float w = hb.x * mix(.34, .2, abs(n) * 2.) * (.85 + .3 * hash(k + 2.));
    float L = hb.y * mix(2.3, .95, abs(n) * 2.) * (.85 + .2 * hash(k + 3.));
    float tip = w * 1.25;
    vec2 u = turn(-n * .55 + (hash(k + 4.) - .5) * .2) * (p - vec2(x, y0 - .02 - L * (1. - r)));
    float hw = u.y < L - tip ? w : w * (L - u.y) / tip;
    lu = vec2(u.x / max(hw, 1e-4), (u.y - L + tip) / w);
    return max(abs(u.x) - hw, -u.y);
}

// 수정 바위 전체까지의 거리. info: 맨 앞에 보이는 기둥의 (lu, 기둥 번호, 그 기둥까지의 거리). 바깥 기둥부터 그려 가운데 기둥이 앞에 옵니다.
float rock(vec2 p, vec2 cc, vec2 hb, float y0, float t, out vec4 info) {
    float sd = 1.; info = vec4(0., 0., 0., 1.);
    for (int i = 0; i < 9; i++) {
        float fi = float(i), k = mod(fi, 2.) < .5 ? fi * .5 : 8. - (fi - 1.) * .5;
        vec2 lu;
        float d = pillar(p, k, cc, hb, y0, t, lu);
        sd = min(sd, d);
        if (d < .002) info = vec4(lu, k, d);
    }
    return sd;
}

void main() {
    vec2 p = (gl_FragCoord.xy - uMid) / uUnit;
    float t = uT;
    bool front = uLayer > .5;
    vec2 cc = uCard.xy, hb = uCard.zw, pc = p - cc;
    float dBox = box(pc, hb, hb.x * .05);
    float out_ = 1. - smoothstep(END - .45, END, t);
    float b = t - BURST, e = t - EMBLEM;
    // 문양(.tera-mark)은 카드 너비의 50%로, 띠가 카드 윗변(포켓몬의 머리 위)에 걸칩니다. gemC는 문양의 가운데입니다.
    float JW = hb.x, JH = JW * .8333, S0 = JW * .6;
    vec2 gemC = cc + vec2(0., hb.y + JH * .25);
    float y0 = cc.y - hb.y; // 바위가 솟는 바닥(카드의 아랫변)
    float charge = smoothstep(RISEN, BURST, t) * step(t, BURST);
    float rising = smoothstep(RISE, RISE + .2, t) * (1. - smoothstep(RISEN - .2, BURST, t));
    float pulse = exp(-max(b, 0.) * 4.) * step(0., b);
    vec3 light = vec3(0.); vec4 body = vec4(0.);

    if (!front) {
        // 바위가 솟는 동안 그 뒤에서 차오르는 빛
        float dRock = box(pc - vec2(0., hb.y * .25), hb * vec2(1.15, 1.3), hb.x * .3);
        light += gem(.35) * exp(-max(dRock, 0.) * 7.) * (.7 * rising + 1.4 * charge) * step(t, BURST + .05);
        // 문양 뒤의 빛과 천천히 도는 빛살
        float r = length(p - gemC), ang = atan(p.y - gemC.y, p.x - gemC.x);
        float on = smoothstep(EMBLEM - .1, EMBLEM + .2, t);
        light += gem(.2) * exp(-r / S0 * 1.5) * on * (.8 + 1.6 * pulse);
        float rays = pow(noise(vec3(cos(ang + t * .3) * 5., sin(ang + t * .3) * 5., t * .3)), 3.);
        light += gem(ang * .16 + t * .1) * rays * exp(-r / S0 * .55) * on * (1.2 + 2.4 * pulse);
        // 테라스탈한 뒤 카드 둘레에 남는 타입 색의 빛
        light += gem(.4) * exp(-max(dBox, 0.) * 10.) * .6 * smoothstep(0., .3, b);
    }

    if (front) {
        // 1. 수정 바위가 바닥에서 솟아오릅니다. 다 솟으면 금이 빛나며 떨리다가 BURST에 깨집니다.
        if (t > RISE && t < BURST) {
            vec2 q = p + vec2(sin(t * 71.), cos(t * 53.)) * .005 * charge * charge;
            vec4 info;
            float sd = rock(q, cc, hb, y0, t, info);
            float on = (1. - smoothstep(-.002, .002, sd)) * smoothstep(y0 - .035, y0 - .015, p.y);
            if (on > 0.) {
                float face = info.x < -.33 ? -1. : (info.x > .33 ? 1. : 0.), tip = step(0., info.y);
                vec3 nrm = normalize(vec3(face * .7, tip * .6, 1.));
                vec3 l = normalize(vec3(cos(t * 1.4) * .8, .5 + .4 * sin(t * .9), 1.));
                float dif = max(dot(nrm, l), 0.), spec = pow(max(dot(reflect(-l, nrm), vec3(0., 0., 1.)), 0.), 18.);
                vec4 F = facets(q * 10. + info.z * 3.1);
                vec3 col = gem(info.z * .11 + face * .09 + tip * .15 + F.y * .08) * (.3 + .8 * dif);
                float crack = exp(-F.x * 32.) * (.12 + 1.6 * charge);
                float rim = exp(-abs(info.w) * 110.);
                float seam = exp(-abs(abs(info.x) - .33) * 30.) * (1. - tip) + exp(-abs(info.y) * 14.) * .8;
                over(body, vec4(mix(col, gem(F.y) * .4, .25), on * .94));
                light += on * (WHITE * spec * .8 + mix(uTint, WHITE, .6) * (rim * 1.1 + seam * .35) + mix(gem(F.y), WHITE, .5) * crack + mix(uTint, WHITE, .7) * charge * charge * .7);
                light += on * WHITE * exp(-pow(q.y - y0 - mix(-.3, 2., fract(t * .75)), 2.) * 30.) * .3;
            }
            // 바위가 땅을 뚫고 나오는 자리의 빛과 위로 날리는 빛 알갱이
            light += gem(.3) * exp(-abs(p.y - y0 + .015) * 28.) * exp(-pow(pc.x / (hb.x * 1.5), 2.)) * rising * 1.2;
            for (int i = 0; i < 20; i++) {
                float k = float(i), f = fract(hash(k + 60.) + t * (.6 + .5 * hash(k + 61.)));
                vec2 d = p - vec2(cc.x + (hash(k + 62.) - .5) * hb.x * 2.8, y0 + f * hb.y * 2.8);
                light += mix(WHITE, gem(hash(k + 63.)), .5) * .00008 / (dot(d, d) + .00005) * sin(f * 3.1416) * (rising + charge);
            }
        }

        if (b > 0.) {
            // 2. 바위가 깨지면서 그 모양의 수정 잔상이 두 겹으로 퍼져 나갑니다.
            if (b < 1.2) for (int j = 0; j < 2; j++) {
                float sc = 1. + b * (1.1 + float(j) * .9);
                vec4 info;
                float sd = rock(cc + (p - cc) / sc, cc, hb, y0, BURST, info) * sc;
                float a = exp(-b * (2.6 + float(j) * 1.4));
                light += (mix(uTint, WHITE, .5) * exp(-abs(sd) * 70.) * 1.1 + mix(uTint, WHITE, .5) * exp(-abs(info.w * sc) * 120.) * .4 * step(sd, 0.)
                    + gem(info.z * .1 + b) * (1. - smoothstep(-.003, .003, sd)) * .22) * a;
            }
            // 결정이 터질 때의 섬광과 무지개 충격파
            float r = length(pc / vec2(1., 1.2));
            light += (WHITE * 1.5 * exp(-r * 2.4) + gem(.3) * exp(-r) * .9) * exp(-b * 7.) * smoothstep(0., .02, b);
            float W = 2.3 * (1. - exp(-b * 3.));
            light += exp(-pow((r - W) / (.02 + b * .06), 2.)) * rainbow(r * .8 - b) * exp(-b * 2.2) * 1.4;

            // 흩어지는 수정 조각. 바깥으로 튀어 나가 돌면서 떨어지고, 돌 때마다 면이 번쩍입니다.
            if (b < 1.7) for (int i = 0; i < 36; i++) {
                float k = float(i);
                vec2 o = cc + (vec2(hash(k * 3.1 + .2), hash(k * 7.3 + .5)) - .5) * 1.8 * hb + vec2(0., hb.y * .2);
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

        // 문양(.tera-mark, HTML)이 솟아날 때 문양 둘레에서 차례로 터지는 반짝임과, 결정이 터질 때 문양에서 번지는 빛의 고리
        if (e > 0.) {
            for (int i = 0; i < 7; i++) {
                float k = float(i), c = e - .08 - k * .05;
                vec2 q = gemC + vec2((hash(k + 40.) - .5) * JW * 1.1, (hash(k + 41.) - .35) * JH * 1.1);
                light += mix(WHITE, gem(hash(k + 42.)), .3) * star(p - q, hb.x * (.05 + .03 * hash(k + 43.))) * exp(-max(c, 0.) * 6.) * smoothstep(-.04, 0., c);
            }
            float rg = length((p - gemC) / vec2(1., .8));
            light += mix(uTint, WHITE, .5) * exp(-pow((rg - JW * (.45 + e * 1.6)) / (.01 + e * .02), 2.)) * exp(-e * 5.) * 1.2;
            if (b > 0.) light += mix(uTint, WHITE, .4) * exp(-pow((rg - JW * (.5 + b * 1.2)) / (.012 + b * .03), 2.)) * exp(-b * 3.5);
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
            // 문양을 카드 너비의 50%로, 아래쪽 25%(띠)가 카드 윗변에 걸치게 놓습니다(셰이더의 JW, JH, gemC와 같은 자리).
            if (mark) {
                const w = r.width * .5, h = w * 100 / 120;
                mark.style.cssText = `left:${r.left + r.width / 2 - box.left - w / 2}px;top:${r.top - box.top - h * .75}px;width:${w}px`;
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
