// Scroll to element by ID (used for documentation anchor links)
window.scrollToElement = function (elementId) {
	var element = document.getElementById(elementId);
	if (element) {
		element.scrollIntoView({ behavior: "smooth", block: "start" });
	}
};

window.panoramicDataDemo = {
	// Monaco's loader can still be fetching the editor when Blazor first renders, so wait for it (up to 10 seconds).
	whenMonacoReady: function () {
		return new Promise(function (resolve) {
			var giveUpAt = Date.now() + 10000;
			(function check() {
				if (window.monaco || Date.now() > giveUpAt) {
					resolve();
				} else {
					setTimeout(check, 50);
				}
			})();
		});
	},
	downloadFiles: function (args) {
		for (var i = 0; i < args.items.length; i++) {
			var url = "/files/download?path=" + args.items[i].path;
			window.panoramicDataDemo.downloadFromUrl(url, args.items[i].name);
		}
	},
	downloadFromUrl: function (url, fileName) {
		var xhr = new XMLHttpRequest();
		xhr.open("GET", url, true);
		xhr.responseType = "blob";
		xhr.onload = function () {
			// Older WebKit browsers only expose the prefixed webkitURL
			var urlCreator = window.webkitURL;
			if (typeof URL !== "undefined") {
				urlCreator = URL;
			}
			var imageUrl = urlCreator.createObjectURL(this.response);
			var tag = document.createElement("a");
			tag.href = imageUrl;
			tag.download = fileName;
			document.body.appendChild(tag);
			tag.click();
			document.body.removeChild(tag);
		};
		xhr.send();
	},
};
