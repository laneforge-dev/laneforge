use serde::Deserialize;

#[derive(Deserialize)]
struct Handshake {
    port: u16,
}

pub fn parse_port(line: &[u8]) -> Option<u16> {
    let text = std::str::from_utf8(line).ok()?.trim();
    serde_json::from_str::<Handshake>(text).ok().map(|handshake| handshake.port)
}

#[cfg(test)]
mod tests {
    use super::parse_port;

    #[test]
    fn parse_port_should_return_port_when_line_is_the_handshake() {
        assert_eq!(parse_port(b"{\"port\":53122}\n"), Some(53122));
    }

    #[test]
    fn parse_port_should_return_none_when_line_is_not_the_handshake() {
        assert_eq!(parse_port(b"info: started"), None);
        assert_eq!(parse_port(b"{\"port\":\"x\"}"), None);
        assert_eq!(parse_port(b"{\"port\":70000}"), None);
    }
}
