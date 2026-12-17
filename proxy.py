from mitmproxy import http
from mitmproxy import ctx

LOCAL_HTTP = ("127.0.0.1", 443)
LOCAL_GAME = ("127.0.0.1", 7001)

SDK_HTTP_ENDPOINTS = {
    ("117.135.214.239", 443),
}

GAME_TCP_ENDPOINTS = {
    ("47.93.170.142", 7001),
    ("182.92.141.171", 7001),
    ("8.141.91.215", 7001),
    ("8.140.17.210", 7027),
}

LEGACY_ENDPOINTS = {
    ("47.94.178.79", 7001): LOCAL_HTTP,
}

HTTP_HOSTS = {
    "117.135.214.239",
    "gf2-zoneinfo.sunborngame.com",
    "gf2-sdk.sunborngame.com",
}

IGNORED_TLS_HOSTS = [
    r"^101\.200\.221\.195:443$",
    r"^sentry-cn\.sunborngame\.com:443$",
]

def load(loader):
    ctx.options.connection_strategy = "lazy"
    ctx.options.upstream_cert = False
    ctx.options.ssl_insecure = True
    ctx.options.ignore_hosts = IGNORED_TLS_HOSTS


def server_connect(data):
    server = getattr(data, "server", data)
    address = server.address

    if address in SDK_HTTP_ENDPOINTS:
        ctx.log.info(f"redirect sdk {address[0]}:{address[1]} -> {LOCAL_HTTP[0]}:{LOCAL_HTTP[1]}")
        server.address = LOCAL_HTTP
    elif address in GAME_TCP_ENDPOINTS or (address[1] == 7001 and address[0] not in {LOCAL_GAME[0], "localhost"}):
        ctx.log.info(f"redirect game {address[0]}:{address[1]} -> {LOCAL_GAME[0]}:{LOCAL_GAME[1]}")
        server.address = LOCAL_GAME
    elif address in LEGACY_ENDPOINTS:
        target = LEGACY_ENDPOINTS[address]
        ctx.log.info(f"redirect legacy {address[0]}:{address[1]} -> {target[0]}:{target[1]}")
        server.address = target


def request(flow: http.HTTPFlow) -> None:
    if flow.request.host in HTTP_HOSTS or flow.request.host.endswith(".sunborngame.com"):
        flow.request.host = "127.0.0.1"
        flow.request.port = 443
