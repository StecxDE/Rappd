function setCookie(name, value, attributes = "") {
    document.cookie = `${encodeURIComponent(name)}=${encodeURIComponent(value)}${attributes ? `; ${attributes}` : ""}`;
}
function getCookie(name) {
    const prefix = `${encodeURIComponent(name)}=`;
    for (const part of document.cookie.split("; ")) {
        if (part.startsWith(prefix))
            return decodeURIComponent(part.substring(prefix.length));
    }
    return null;
}
function deleteCookie(name, path = "/", domain) {
    document.cookie = `${encodeURIComponent(name)}=; Max-Age=0; Path=${path}${domain ? `; Domain=${domain}` : ""}`;
}
export {
    setCookie,
    getCookie,
    deleteCookie
}