window.appCulture = {
    set: function (culture) {
        document.documentElement.lang = culture;
        const value = encodeURIComponent(`c=${culture}|uic=${culture}`);
        let cookie = `.AspNetCore.Culture=${value}; path=/; SameSite=Lax`;
        if (window.location.protocol === "https:") cookie += "; Secure";
        document.cookie = cookie;
    }
};
