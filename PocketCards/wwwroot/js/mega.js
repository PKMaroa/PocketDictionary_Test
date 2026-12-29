// 메가진화 연출을 그래픽 카드(WebGL)로 그립니다. 메가진화 카드의 상세 창을 열 때만 app.js가 받습니다.
// 시간은 CSS 애니메이션(.mega의 mega-clock)을 그대로 따라가므로 카드가 나타나는 때와 항상 맞습니다.
// 쓸 수 없는 기기(그래픽 가속 없음)에서는 prepare가 false를 돌려주고, app.css의 간단한 연출이 대신 나옵니다.
(() => {
    // 길이의 단위는 카드 너비, 원점은 카드 가운데, 시간은 초입니다. 1.5초에 구체가 터집니다.
    const fragment = `
precision highp float;
uniform vec2 uMid; uniform float uUnit, uT;
const float BURST = 1.5;
const vec3 PINK = vec3(1., .16, .82), VIOLET = vec3(.46, .13, 1.), ICE = vec3(.62, .9, 1.), GOLD = vec3(1., .74, .22);

float hash(float n) { return fract(sin(n) * 43758.5453); }
float hash3(vec3 p) { p = fract(p * .3183099 + .1); p *= 17.; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float noise(vec3 x) {
    vec3 i = floor(x), f = fract(x); f = f * f * (3. - 2. * f);
    return mix(mix(mix(hash3(i), hash3(i + vec3(1, 0, 0)), f.x), mix(hash3(i + vec3(0, 1, 0)), hash3(i + vec3(1, 1, 0)), f.x), f.y),
               mix(mix(hash3(i + vec3(0, 0, 1)), hash3(i + vec3(1, 0, 1)), f.x), mix(hash3(i + vec3(0, 1, 1)), hash3(i + vec3(1, 1, 1)), f.x), f.y), f.z);
}
float fbm(vec3 p) { return noise(p) * .54 + noise(p * 2.03 + 7.) * .28 + noise(p * 4.1 + 3.) * .18; }
mat2 turn(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

// 구체 표면의 한 점에서 빛의 띠. 가로로 길게 늘인 노이즈라 붓질처럼 휘감깁니다. x: 흰 심, y: 분홍 가장자리
vec2 strands(vec3 n, float spin, float seed, float power) {
    n.xy *= turn(.42); n.yz *= turn(.3);
    n.xz *= turn(spin + n.y * 1.5);
    vec3 q = vec3(n.x * 1.15, n.y * 5.2 + n.x * .5, n.z * 1.15) + seed;
    float v = fbm(q) + (noise(vec3(n.x * 2.4, n.y * 34., n.z * 2.4) + seed) - .5) * .13;
    float cut = mix(.66, .5, power);
    float core = smoothstep(cut, cut + .07, v);
    return vec2(core, smoothstep(cut - .13, cut + .03, v) * (1. - core * .6));
}
float spark(vec2 p, vec2 a, vec2 b, float w) { vec2 d = b - a; float k = clamp(dot(p - a, d) / max(dot(d, d), 1e-5), 0., 1.); float r = length(p - a - d * k); return w * w / (r * r + w * w * .35) * (.25 + .75 * k); }

void main() {
    vec2 p = (gl_FragCoord.xy - uMid) / uUnit;
    float t = uT, b = t - BURST, r = length(p), ang = atan(p.y, p.x);
    vec3 light = vec3(0.); vec4 body = vec4(0.);
    float grow = smoothstep(.22, .62, t), charge = smoothstep(.5, 1.45, t);
    float squeeze = 1. - .2 * smoothstep(1.3, BURST, t);
    float R = .56 * grow * (1. + .1 * sin(clamp((t - .4) / .3, 0., 1.) * 3.1416)) * squeeze * (1. + .012 * sin(t * 47.));
    float life = 1.;
    if (b > 0.) { R = .45 * (1. + b * 3.4); life = pow(max(0., 1. - b / .42), 1.6); }

    // 뒤편 안개: 구체에서 피어오르는 보랏빛 기운
    float haze = fbm(vec3(p * 2.6, t * 1.3)) * fbm(vec3(p * 5. + 9., -t * 1.8));
    light += mix(VIOLET, PINK, haze * 1.6) * haze * exp(-r * 2.1) * 1.7 * grow * (b > 0. ? exp(-b * 2.6) : 1.);

    if (R > .01 && life > 0.) {
        float q = r / R;
        if (q < 1.) {
            float z = sqrt(1. - q * q), spin = t * 9. + charge * charge * 7.;
            vec3 n = vec3(p / R, z);
            vec2 far = strands(vec3(n.xy, -z), spin, 3., .55 + charge * .4);
            vec2 near = strands(n, spin, 3., .55 + charge * .4);
            float zi = sqrt(max(0., 1. - q * q / .7));
            vec2 inner = zi > 0. ? strands(vec3(n.xy / .84, zi), -spin * .8, 21., .3 + charge * .45) : vec2(0.);
            float rim = pow(q, 7.);
            body = vec4(mix(vec3(.2, .06, .34), vec3(.07, .01, .16), q), (.5 + .3 * q) * life);
            light += life * (VIOLET * far.y * .5 + vec3(.8, .6, 1.) * far.x * .35);
            light += life * (ICE * exp(-q * q * 5.) * (.35 + 1.9 * charge));
            light += life * (PINK * inner.y * .55 + vec3(1., .85, 1.) * inner.x * .7);
            light += life * (PINK * near.y * 1.5 + vec3(1., .93, 1.) * near.x * (2. + charge)) * (.55 + .45 * z);
            light += life * mix(PINK, ICE, .35) * rim * 1.5;
        } else {
            // 구체 밖으로 번지는 빛과 넘실거리는 불꽃
            float lick = fbm(vec3(cos(ang) * 2.2, sin(ang) * 2.2, q * 2. - t * 5.));
            light += life * PINK * exp(-(q - 1.) * mix(11., 4.2, lick)) * (1. + charge) ;
            light += life * vec3(1., .8, 1.) * exp(-(q - 1.) * 34.) * 1.3;
        }
    }

    // 오른쪽 위에서 꽂히는 광선
    float beam = smoothstep(.02, .16, t) * (1. - smoothstep(BURST - .12, BURST + .04, t));
    if (beam > 0.) {
        vec2 d = normalize(vec2(.74, .67)); float s = dot(p, d), w = abs(dot(p, vec2(-d.y, d.x)));
        float head = mix(1.7, max(R * .92, .02), smoothstep(.02, .24, t)), flick = .8 + .35 * noise(vec3(s * 5. - t * 34., t * 20., 1.));
        float on = smoothstep(head - .03, head + .05, s) * beam * flick;
        light += on * (vec3(1., .97, .85) * exp(-w * w * 2600.) * 3.2 + GOLD * exp(-w * 24.) * 1.5 + GOLD * exp(-w * 7.) * .22);
        vec2 hit = p - d * head; float hr = length(hit), ha = atan(hit.y, hit.x);
        light += beam * flick * (vec3(1., .92, .7) * .006 / (hr * hr + .0035) + GOLD * exp(-hr * 9.) * (.4 + .9 * pow(noise(vec3(ha * 4., t * 16., 5.)), 3.)));
    }

    // 구체로 빨려드는 입자
    if (t > .15 && b < 0.) for (int i = 0; i < 26; i++) {
        float k = float(i), f = fract(hash(k) + t * (.9 + hash(k + 50.) * .8)), a = hash(k + 9.) * 6.283 + f * 1.9;
        float d0 = mix(1.15, .5, f * f), d1 = d0 + .05 + .09 * f; vec2 u = vec2(cos(a), sin(a)), v = vec2(cos(a - .09), sin(a - .09));
        light += mix(PINK, ICE, hash(k + 3.)) * spark(p, v * d1, u * d0, .0042) * smoothstep(0., .25, f) * (1. - smoothstep(.85, 1., f)) * smoothstep(.15, .4, t);
    }

    if (b > 0.) {
        // 폭발: 섬광, 빛살, 색이 갈라지는 충격파, 불꽃
        light += (vec3(1., .9, 1.) * 3.4 * exp(-r * 2.3) + PINK * exp(-r * 1.1) * .9) * exp(-b * 4.6) * smoothstep(0., .03, b);
        float ray = pow(noise(vec3(cos(ang) * 7., sin(ang) * 7., b * 1.4)), 4.) + .5 * pow(noise(vec3(cos(ang) * 19., sin(ang) * 19., 4.)), 6.);
        light += mix(vec3(1., .85, 1.), GOLD, .3) * ray * 5. * exp(-r * 1.5) * exp(-b * 3.4);
        float W = 1.75 * (1. - exp(-b * 2.7)), thin = .016 + b * .05;
        vec3 o = (vec3(r) - W * vec3(1.03, 1., .965)) / thin;
        light += exp(-o * o) * vec3(1.5, 1., 1.6) * exp(-b * 2.5) * 1.5;
        float W2 = 1.1 * (1. - exp(-b * 2.2)); o = (vec3(r) - W2 * vec3(1.03, 1., .965)) / (thin * .7);
        light += exp(-o * o) * vec3(1.1, .5, 1.4) * exp(-b * 3.2);
        for (int i = 0; i < 38; i++) {
            float k = float(i), a = k * .1653 + hash(k) * .16, v = .55 + 1.15 * hash(k + 20.), e = 1. - exp(-b * 3.1), e0 = 1. - exp(-max(0., b - .05) * 3.1);
            vec2 u = vec2(cos(a), sin(a)); vec2 fall = vec2(0., -.22 * b * b);
            light += mix(mix(PINK, GOLD, hash(k + 7.)), vec3(1.), .35) * spark(p, u * v * e0 + fall, u * v * e + fall, .0052) * exp(-b * (1.7 + 1.5 * hash(k + 31.))) * (.65 + .35 * sin(t * 60. + k * 9.));
        }
    }

    light *= 1. - smoothstep(2.35, 2.7, t);
    vec3 c = 1. - exp(-light * 1.25);
    c += (hash3(vec3(gl_FragCoord.xy, t)) - .5) / 160. * step(.004, max(c.r, max(c.g, c.b)));
    c = clamp(c, 0., 1.);
    float glow = max(c.r, max(c.g, c.b));
    gl_FragColor = vec4(c + body.rgb * body.a * (1. - glow), max(glow, glow + body.a * (1. - glow)));
}`;
    let canvas, gl, at = {}, ready;

    const setup = () => {
        canvas = document.createElement('canvas');
        canvas.addEventListener('webglcontextlost', () => { ready = undefined; });
        gl = canvas.getContext('webgl', { premultipliedAlpha: true, antialias: false, depth: false, failIfMajorPerformanceCaveat: true, powerPreference: 'high-performance' });
        if (!gl) return false;
        const program = gl.createProgram();
        for (const [type, source] of [[gl.VERTEX_SHADER, 'attribute vec2 a; void main() { gl_Position = vec4(a, 0., 1.); }'], [gl.FRAGMENT_SHADER, fragment]]) {
            const shader = gl.createShader(type);
            gl.shaderSource(shader, source);
            gl.compileShader(shader);
            gl.attachShader(program, shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
            console.warn('메가진화 연출을 준비하지 못했습니다.', gl.getAttachedShaders(program).map(s => gl.getShaderInfoLog(s)).join('\n'));
            return false;
        }
        gl.useProgram(program);
        gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
        gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
        const corner = gl.getAttribLocation(program, 'a');
        gl.enableVertexAttribArray(corner);
        gl.vertexAttribPointer(corner, 2, gl.FLOAT, false, 0, 0);
        for (const name of ['uMid', 'uUnit', 'uT']) at[name] = gl.getUniformLocation(program, name);
        return true;
    };

    // art: CardArt의 바깥 요소. 연출이 끝나거나 창이 닫히면 끝나는 Promise를 돌려줍니다.
    const play = (art, clock) => new Promise(done => {
        const layer = art.querySelector('.mega'), stage = art.closest('.card-stage').getBoundingClientRect(), card = art.getBoundingClientRect();
        // 왼쪽 칸 전체를 덮되, 긴 상세 창에서는 카드 아래로 반 장까지만 그립니다.
        const width = stage.width, height = Math.min(stage.height, card.bottom - stage.top + card.height / 2);
        canvas.style.cssText = `left:${stage.left - card.left}px;top:${stage.top - card.top}px;width:${width}px;height:${height}px`;
        // 화면이 아주 촘촘해도 약 90만 점까지만 그리고, 느리면 더 줄입니다.
        let scale = Math.min(devicePixelRatio || 1, 2, Math.sqrt(9e5 / (width * height))), last = 0, slow = 0;
        const resize = () => {
            canvas.width = Math.round(width * scale);
            canvas.height = Math.round(height * scale);
            gl.viewport(0, 0, canvas.width, canvas.height);
            gl.uniform2f(at.uMid, (card.left + card.width / 2 - stage.left) * scale, canvas.height - (card.top + card.height / 2 - stage.top) * scale);
            gl.uniform1f(at.uUnit, card.width * scale);
        };
        resize();
        layer.prepend(canvas);
        const frame = now => {
            if (!art.isConnected || clock.playState === 'finished' || clock.playState === 'idle' || gl.isContextLost()) {
                canvas.remove();
                return done();
            }
            // 한두 번 끊긴 것으로는 줄이지 않고, 계속 느릴 때만 줄입니다.
            if (last) slow = slow * .9 + Math.min(now - last, 60) * .1;
            last = now;
            if (slow > 24 && scale > .7) { scale *= .75; slow = 0; last = 0; resize(); }
            gl.uniform1f(at.uT, (clock.currentTime ?? 0) / 1000);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
            requestAnimationFrame(frame);
        };
        requestAnimationFrame(frame);
    });

    window.megaEvolution = { prepare: () => ready ??= setup(), play };
})();
