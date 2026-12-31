// 테라스탈 포켓몬의 테라스탈 연출을 그래픽 카드(WebGL)로 그립니다. 테라스탈 카드의 상세 창을 열 때만 app.js가 받습니다.
// 프리즘 빛이 카드로 모여들면, 타입 색의 보석 결정이 아래에서부터 한 면씩 자라 카드를 감쌉니다. 결정에 금이 가며 떨리다가
// 섬광과 함께 조각조각 부서져 흩어지고, 결정 광택이 카드를 한 번 훑은 뒤 카드 위에 테라스탈 보석관이 빛나며 나타납니다.
// 시간은 CSS 애니메이션(.tera의 mega-clock)을 그대로 따라갑니다. 카드의 밝기와 떨림은 app.css의 tera-card입니다.
// 뒤쪽(uLayer 0)의 빛은 카드 뒤의 캔버스에 옮겨 놓고, 앞쪽(uLayer 1)의 결정과 조각과 보석관은 카드 앞의 캔버스에 그립니다.
// 쓸 수 없는 기기(그래픽 가속 없음)에서는 prepare가 false를 돌려주고, app.css의 간단한 연출이 대신 나옵니다.
(() => {
    // 길이의 단위는 카드 너비, 원점은 카드 자리의 가운데, y는 위쪽이 +, 시간은 초입니다.
    const fragment = `
precision highp float;
uniform vec2 uMid; uniform float uUnit, uT, uLayer, uStellar; uniform vec4 uCard; uniform vec3 uTint;
const float FORM = .45, SEALED = 1.3, CRACK = 1.4, BREAK = 1.95, CROWN = 2.2, END = 3.8;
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

// 보석의 면(보로노이 칸). x: 칸 경계까지의 거리, y: 칸 번호(0~1), zw: 칸 가운데까지의 벡터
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
    float b = t - BREAK;
    // 결정은 모서리를 깎은 보석 모양으로 카드를 바짝 감쌉니다(상세 창의 왼쪽 칸이 카드보다 조금만 넓습니다).
    vec2 H = vec2(hb.x * 1.1, hb.y * 1.07);
    float charge = smoothstep(FORM, BREAK, t) * step(t, BREAK);
    vec3 light = vec3(0.); vec4 body = vec4(0.);

    if (!front) {
        // 카드 뒤에서 차오르는 결정의 빛과, 천천히 도는 빛살
        float r = length(pc / vec2(1., 1.25)), ang = atan(pc.y, pc.x);
        float glow = .35 * smoothstep(0., .4, t) + 1.1 * charge + 1.6 * exp(-max(b, 0.) * 2.5) * step(0., b);
        light += gem(.15) * exp(-r * 2.3) * glow * (1. - smoothstep(BREAK + .2, END, t) * .7);
        float rays = pow(noise(vec3(cos(ang + t * .25) * 5., sin(ang + t * .25) * 5., t * .3)), 3.);
        light += gem(ang * .16 + t * .1) * rays * exp(-r * 1.3) * (charge * 1.6 + 2.6 * exp(-max(b, 0.) * 1.8) * step(0., b));
        // 테라스탈한 뒤 카드 둘레에 남는 타입 색의 빛
        light += gem(.4) * exp(-max(dBox, 0.) * 9.) * .55 * smoothstep(0., .3, b);
    }

    if (front) {
        // 프리즘 빛 알갱이가 소용돌이치며 카드로 모여듭니다.
        if (t < SEALED) for (int i = 0; i < 26; i++) {
            float k = float(i), f = fract(hash(k) + t * .85);
            float ang = hash(k + 5.) * 6.283 + f * 2.6, R = mix(1.35, .04, f * f);
            vec2 d = p - (cc + vec2(cos(ang), sin(ang) * 1.2) * R);
            light += gem(hash(k + 9.)) * .00011 / (dot(d, d) + .00007) * sin(f * 3.1416) * smoothstep(0., .25, t) * (1. - smoothstep(SEALED - .35, SEALED, t));
        }

        // 보석 결정. 아래에서부터 한 면씩 자라 카드를 감싸고, 금이 가며 떨리다가 BREAK에 부서집니다.
        float shake = smoothstep(CRACK, BREAK, t);
        vec2 q = pc + vec2(sin(t * 83.), cos(t * 71.)) * .007 * shake;
        float sd0 = max(max(abs(q.x) / H.x, abs(q.y) / H.y), (abs(q.x) / H.x + abs(q.y) / H.y) * .56) - 1.;
        if (t < BREAK && t > FORM - .1 && sd0 < .08) {
            float level = mix(-H.y - .15, H.y + .15, smoothstep(FORM, SEALED, t));
            float S1 = hb.x * .2, S2 = hb.x * .5;
            vec4 f = facets(q / S1), F = facets(q / S2 + 3.7);
            // 큰 면마다 테두리를 조금씩 들쭉날쭉하게 해 깎은 결정처럼 보이게 합니다.
            float sd = sd0 - (hash(F.y * 3.) - .5) * .06;
            float grown = level - (q.y + F.w * S2) - (hash(F.y * 13.) - .5) * .1;
            float on = smoothstep(0., .04, grown) * (1. - smoothstep(-.01, .01, sd));
            if (on > 0.) {
                float s1, s2;
                // 큰 컷 면이 바탕이고, 면 안에서 밝기가 한쪽으로 기울어 평평한 보석면처럼 보입니다. 잔면은 살짝만 비칩니다.
                vec3 col = shade(F.y + .5, t * .8, s2) * (.85 + dot(F.zw, vec2(hash(F.y * 5.) - .5, hash(F.y * 9.) - .5)) * 1.6);
                col = mix(col, shade(f.y, t, s1), .18);
                float edge = exp(-F.x * 40.) * 1.1 + exp(-f.x * 40.) * .25;
                float born = exp(-grown * 13.);
                over(body, vec4(mix(col, WHITE, .12) * .8, on * mix(.42, .7, charge)));
                light += on * (gem(F.y + t * .2) * edge * .8 + WHITE * (s2 * .6 + s1 * .15) + mix(uTint, WHITE, .5) * born * 1.5 + gem(F.y) * charge * .35);
                // 결정 위를 비스듬히 지나가는 광택
                light += on * WHITE * exp(-pow(q.x * .7 + q.y * .5 - mix(-1.3, 1.3, fract(t * .7)), 2.) * 50.) * .45;
                // 결정의 바깥 테두리
                light += on * mix(uTint, WHITE, .6) * exp(-abs(sd) * 45.) * 1.3;
                // 금. 가운데에서부터 번져 나가며 깜박입니다.
                float cr = smoothstep(CRACK, BREAK - .05, t);
                if (cr > 0.) {
                    vec4 C = facets(q / (hb.x * .3) + 9.1);
                    float reach = smoothstep(.05, -.05, length(q / vec2(H.x, H.y)) - cr * 1.25);
                    float flick = .7 + .6 * step(.5, hash(floor(t * 30.) + C.y * 9.));
                    light += mix(WHITE, uTint, .25) * exp(-C.x * 70.) * reach * flick * (1. + cr * 2.);
                }
            }
            // 결정이 자라는 경계선
            light += mix(uTint, WHITE, .5) * exp(-abs(q.y - level) * 28.) * (1. - smoothstep(-.02, .02, sd)) * smoothstep(FORM, FORM + .1, t) * (1. - smoothstep(SEALED - .1, SEALED + .1, t)) * .9;
        }

        if (b > 0.) {
            // 섬광과 무지개 충격파
            float r = length(pc / vec2(1., 1.2));
            light += (WHITE * 2. * exp(-r * 2.4) + gem(.3) * exp(-r) * 1.1) * exp(-b * 7.) * smoothstep(0., .02, b);
            float W = 2.3 * (1. - exp(-b * 3.));
            light += exp(-pow((r - W) / (.02 + b * .06), 2.)) * rainbow(r * .8 - b) * exp(-b * 2.2) * 1.6;

            // 부서진 결정 조각. 바깥으로 튀어 나가 돌면서 떨어지고, 돌 때마다 면이 번쩍입니다.
            if (b < 1.8) for (int i = 0; i < 40; i++) {
                float k = float(i);
                vec2 o = cc + (vec2(hash(k * 3.1 + .2), hash(k * 7.3 + .5)) - .5) * 1.6 * H;
                vec2 dir = normalize(o - cc + (vec2(hash(k + 1.), hash(k + 2.)) - .5) * .4);
                float sp = .7 + hash(k + 4.) * 1.7;
                vec2 pos = o + dir * sp * b * (1. - b * .22) + vec2(0., -.85 * b * b);
                float s = hb.x * (.07 + .13 * hash(k + 5.)) * (1. - b * .3);
                vec2 d = p - pos;
                if (dot(d, d) > s * s * 1.7) continue;
                float rot = hash(k + 6.) * 6.283 + b * (hash(k + 7.) - .5) * 16.;
                d = turn(rot) * d / s;
                float e = tri(d, vec2(0., 1.), vec2(-.85, -.7 + hash(k + 8.) * .4), vec2(.8, -.6));
                float inside = 1. - smoothstep(-.05, .02, e);
                float flip = .5 + .5 * sin(rot * 2. + k), half_ = step(0., d.x - d.y * .1);
                float fade = 1. - smoothstep(.8, 1.8, b);
                vec3 col = gem(hash(k + 9.) + b * .2);
                over(body, vec4(mix(col, WHITE, .2) * (.5 + .5 * mix(flip, 1. - flip, half_)), inside * .75 * fade));
                light += (mix(col, WHITE, .5) * exp(-abs(e) * 22.) * 1.1 + WHITE * pow(flip, 10.) * inside * 1.4) * fade;
            }

            // 카드를 한 번 훑고 지나가는 결정 광택
            if (dBox < 0.) {
                float a = smoothstep(0., .08, b) * (1. - smoothstep(.8, END - BREAK - .1, b));
                vec4 f = facets(pc / (hb.x * .2) + 1.3);
                float s1; vec3 col = shade(f.y, t * 1.4, s1);
                float band = exp(-pow(pc.x * .8 + pc.y * .6 - mix(-1.6, 1.6, smoothstep(.05, 1.1, b)), 2.) * 38.);
                light += ((col * .22 + WHITE * s1 * .3 + gem(f.y) * exp(-f.x * 30.) * .35) * (.35 + band) + WHITE * band * .3) * a;
            }

            // 카드 둘레에서 반짝이는 빛
            for (int i = 0; i < 14; i++) {
                float k = float(i), ph = fract(hash(k + 30.) + b * (.6 + hash(k + 31.) * .5));
                vec2 pos = cc + (vec2(hash(k + 32.), hash(k + 33.)) - .5) * 2. * hb * 1.25;
                light += mix(WHITE, gem(hash(k + 34.)), .4) * star(p - pos, hb.x * .05) * pow(sin(ph * 3.1416), 4.) * smoothstep(.2, .5, b) * .9;
            }
        }

        // 테라스탈 보석관. 다섯 갈래의 결정과 가운데 보석이 카드 윗부분에 튀어나오듯 나타나 천천히 떠 있습니다.
        // 카드 위쪽에는 빈자리가 거의 없어, 결정 끝이 카드 윗변에 닿도록 카드 안쪽에 둡니다.
        float ca = smoothstep(CROWN, CROWN + .12, t) * out_;
        if (ca > 0.) {
            float c = t - CROWN;
            float S0 = hb.x * .55, S = S0 * smoothstep(0., .18, c) * (1. + .22 * exp(-c * 6.) * sin(c * 22.));
            vec2 d = p - (cc + vec2(0., hb.y - S0 * 1.02 + .01 * sin(t * 3.)));
            light += gem(.2) * exp(-length(d - vec2(0., S * .4)) / max(S, 1e-3) * 2.2) * .7 * ca;
            if (S > 1e-3 && length(d) < S * 1.4) {
                float best = 0., id = 0., sdist = 1.;
                // 바깥 결정부터 그려 가운데 결정이 맨 위에 옵니다.
                for (int i = 0; i < 5; i++) {
                    float k = float(i < 2 ? i - 2 : (i < 4 ? i - 1 : 0));
                    float ang = k * .46, L = S * (1.1 - abs(k) * .2), w = S * (.21 - abs(k) * .02), m = L * .32;
                    vec2 u = vec2(dot(d, vec2(cos(ang), -sin(ang))), dot(d, vec2(sin(ang), cos(ang))) + S * .08);
                    float hw = u.y < m ? w * (.25 + .75 * u.y / m) : w * (L - u.y) / (L - m);
                    float e = max(abs(u.x) - hw, max(-u.y, u.y - L));
                    if (e < .003) { best = 1. - smoothstep(-.003, .003, e); id = k * 4. + step(0., u.x) + 2. * step(m, u.y); sdist = e; }
                }
                // 가운데 육각 보석
                vec2 g = d - vec2(0., S * .12);
                float hex = max(abs(g.x) * .866 + abs(g.y) * .5, abs(g.y)) - S * .2;
                if (hex < .003) { best = 1. - smoothstep(-.003, .003, hex); id = 30. + floor((atan(g.y, g.x) + 3.1416) / 1.0472); sdist = hex; }
                if (best > 0.) {
                    float s1; vec3 col = shade(fract(id * .137 + .3), t * .9, s1);
                    float glint = exp(-pow(d.x * .7 + d.y * .4 - mix(-S * 1.6, S * 1.6, fract(c * .7)), 2.) / (S * S) * 40.);
                    // 안쪽 테두리를 어둡게 해 밝은 카드 위에서도 또렷하게 보입니다.
                    float rim = exp(-abs(sdist) / S * 22.);
                    over(body, vec4(mix(col * 1.15, col * .3, rim * .7), best * ca));
                    light += best * ca * (WHITE * (s1 * .9 + glint * 1.2) + mix(uTint, WHITE, .7) * exp(-abs(sdist) / S * 70.) * 1.1 + gem(id * .1) * .3);
                }
            }
            // 보석관이 나타날 때 결정 끝에서 터지는 반짝임
            for (int i = 0; i < 5; i++) {
                float k = float(i) - 2., ang = k * .46, L = S * (1.1 - abs(k) * .2);
                vec2 tip = vec2(sin(ang), cos(ang)) * L - vec2(0., S * .08);
                light += WHITE * star(d - tip, hb.x * .07) * exp(-max(c - .1 - abs(k) * .05, 0.) * 5.) * smoothstep(.05, .12, c) * ca;
            }
        }
    }

    light *= out_;
    vec3 col = 1. - exp(-light * 1.2);
    col += (hash3(vec3(gl_FragCoord.xy, t)) - .5) / 160. * step(.004, max(col.r, max(col.g, col.b)));
    col = clamp(col, 0., 1.);
    float glow = max(col.r, max(col.g, col.b));
    body.a *= out_;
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
        const stage = art.closest('.card-stage').getBoundingClientRect(), box = art.getBoundingClientRect(), card = art.querySelector('.tera-card');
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
            // 떨리는 카드의 지금 위치와 크기(카드 너비 단위, 위쪽이 +)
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

    window.terastal = { prepare: () => ready ??= setup(), play };
})();
